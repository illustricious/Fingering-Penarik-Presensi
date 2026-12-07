using System.Buffers.Binary;
using System.Text;

namespace Fingering.Core;

// Log admin (super log) dan tulis balik sidik jari untuk dialek 13_1.
// Perintah dan susunan byte hasil bongkar CIF13_1 di FKAttend.dll; BELUM diuji di mesin nyata.

public sealed record AdminLog(string AdminPin, string TargetPin, int Action, int BackupNo, DateTime? At);

public static class MachineExtras
{
    public const int AdminLogSize = 0x48, FingerRecordSize = 0x674;

    public static AdminLog ParseAdminLog(ReadOnlySpan<byte> b)
    {
        int date = BinaryPrimitives.ReadUInt16LittleEndian(b[0x44..]), time = BinaryPrimitives.ReadUInt16LittleEndian(b[0x46..]);
        var at = Layouts.MkTime((date & 0xfff) + 1900, date >> 12, time & 0x1f, time >> 5 & 0x1f, time >> 10, 0);
        return new(Layouts.IdText(b.Slice(4, 32)), Layouts.IdText(b.Slice(36, 32)), b[1], b[3], at);
    }

    /// <summary>Baca saja: jumlah (status 7) lalu data (0xA3).</summary>
    public static async Task<List<AdminLog>> AdminLogs(this FkClient c)
    {
        var (code, count) = await c.SendCommand(Cmd.Status, 7);
        if (code != 1) throw new FkException($"hitung log admin ditolak (kode {code:X2})");
        if (count > 100_000) throw new FkException("jumlah log admin di luar batas");
        var list = new List<AdminLog>();
        if (count == 0) return list;
        var data = await c.ReadData(Cmd.AdminLog, 0, (int)count * AdminLogSize);
        for (int off = 0; off + AdminLogSize <= data.Length; off += AdminLogSize)
            list.Add(ParseAdminLog(data.AsSpan(off, AdminLogSize)));
        return list;
    }

    /// <summary>MENGUBAH mesin: tulis satu template jari (rekaman hasil EnrollData) dengan hak akses yang diminta.</summary>
    public static async Task PutFinger(this FkClient c, string id, int backup, int privilege, byte[] record)
    {
        if (backup is < 0 or > 9 || record.Length != FingerRecordSize) throw new FkException("template sidik jari tidak sah");
        var b = (byte[])record.Clone();
        b.AsSpan(0, 32).Clear();
        Encoding.Latin1.GetBytes(id, 0, Math.Min(id.Length, 32), b, 0);
        b[32] = (byte)backup; b[50] = (byte)privilege;
        c.LastVal = (uint)privilege;
        var (code, _) = await c.WriteData(Cmd.PutEnroll, (uint)backup, b);
        if (code != 1) throw new FkException($"tulis sidik jari ditolak mesin (kode {code:X2})");
    }
}

public sealed partial class Hub
{
    public Job AdminLogReport(long deviceId) => Session(deviceId, "log-admin", async (d, c, info, j) =>
    {
        if (info.Dialect != "13_1") throw new FkException("log admin baru didukung untuk dialek 13_1");
        var logs = await c.AdminLogs();
        var names = Store.Employees("").ToDictionary(e => e.Pin, e => e.Name);
        string Who(string pin) => pin == "" ? "-" : names.TryGetValue(pin, out var n) ? $"{pin} {n}" : pin;
        foreach (var l in logs.TakeLast(300))
            j.Line($"{(l.At is { } at ? at.ToString("yyyy-MM-dd HH:mm") : "waktu tidak sah")}  admin {Who(l.AdminPin)} -> user {Who(l.TargetPin)}  aksi={l.Action} data={l.BackupNo}");
        return $"{logs.Count} log admin dibaca" + (logs.Count > 300 ? " (300 terakhir ditampilkan)" : "");
    });

    /// <summary>
    /// Salin sidik jari yang sudah diunduh (dari sourceDeviceId) ke mesin tujuan. Tidak menimpa user yang sudah punya jari,
    /// tidak menyalin hak admin, dan membaca ulang tiap template untuk memastikan isinya sama.
    /// </summary>
    public Job RestoreFingers(long targetDeviceId, long sourceDeviceId, string pin) => Session(targetDeviceId, "pulihkan-jari", async (d, c, info, j) =>
    {
        RequireUsersAllowed(info);
        pin = pin.Trim();
        var fingers = Store.Templates(pin, sourceDeviceId)
            .Where(t => t.backup is >= 0 and <= 9 && t.data.Length == MachineExtras.FingerRecordSize).ToList();
        if (fingers.Count == 0) throw new FkException($"tidak ada cadangan sidik jari PIN {pin} dari mesin sumber (UNDUH SIDIK JARI dulu)");
        var existing = (await c.ReadUsers()).FirstOrDefault(u => u.Id == pin);
        if (existing is { Fingers: > 0 }) throw new FkException($"PIN {pin} sudah punya sidik jari di mesin ini; tidak ditimpa");
        int privilege = existing?.Privilege ?? 0;
        foreach (var (backup, data) in fingers)
        {
            await c.PutFinger(pin, backup, privilege, data);
            var back = await c.EnrollData(pin, backup);
            if (!back.AsSpan(52).SequenceEqual(data.AsSpan(52)))
                throw new FkException($"jari {backup}: data yang terbaca ulang berbeda; periksa PIN {pin} di mesin");
            j.Line($"== jari {backup} tertulis dan cocok saat dibaca ulang");
        }
        var name = Store.Employees(pin).FirstOrDefault(e => e.Pin == pin)?.Name;
        if (existing == null && !string.IsNullOrWhiteSpace(name)) await c.SetUserName(pin, name);
        return $"{fingers.Count} sidik jari PIN {pin} disalin. Coba tempel jari di mesin untuk memastikan";
    });
}
