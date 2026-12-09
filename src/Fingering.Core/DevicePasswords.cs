using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Fingering.Core;

public enum PasswordDataFormat { Unknown, Empty, NumericTextCandidate, Decrypted, DecryptedLegacy }
public sealed record PasswordAnalysis(PasswordDataFormat Format, string? Candidate = null, string Diagnostic = "");

/// <summary>Interpretasi record password CIF13_1 dan dekripsi HS3760 / HS4720 dari DLL Fingerspot lama.</summary>
public static class MachinePassword
{
    const int PasswordRecordLength = 84;
    const int PasswordDataOffset = 52;
    const int EncryptedPasswordLength = 12;

    /// <summary>CIF10_1: record 80 byte, 16 byte sandi di offset 64 ("PWD_HS1"). Penyandiannya belum terbukti di mesin.</summary>
    const int ShortRecordLength = 80;

    public static bool IsRecordLength(int length) => length is PasswordRecordLength or ShortRecordLength or 56 or 68;

    /// <summary>Dialek 11/12/14 (56 byte) dan 13 (68 byte): sandi HS3760 di 32 byte terakhir. Dari DLL, belum diuji di mesin.</summary>
    static PasswordAnalysis AnalyzeMiddle(ReadOnlySpan<byte> raw)
    {
        var data = raw[^32..];
        if (data.IndexOfAnyExcept((byte)0) < 0) return new(PasswordDataFormat.Empty, Diagnostic: $"Record {raw.Length} byte; field password kosong.");
        return ReadNumericPassword(DecryptHs3760(data[..EncryptedPasswordLength])) is { } found
            ? new(PasswordDataFormat.NumericTextCandidate, found, $"Record {raw.Length} byte; HS3760 menurut DLL, belum diuji di mesin.")
            : new(PasswordDataFormat.Unknown, Diagnostic: $"Record {raw.Length} byte; HS3760 tidak cocok.");
    }

    static PasswordAnalysis AnalyzeShort(ReadOnlySpan<byte> raw)
    {
        var data = raw.Slice(64, 16);
        if (data.IndexOfAnyExcept((byte)0) < 0) return new(PasswordDataFormat.Empty, Diagnostic: "Record 80 byte; field password kosong.");
        var found = ReadNumericPassword(data) ?? ReadNumericPassword(DecryptHs3760(data[..EncryptedPasswordLength]))
            ?? (data[4..].IndexOfAnyExcept((byte)0) < 0 ? ReadHs4720Password(data[..4]) : null);
        return found is not null
            ? new(PasswordDataFormat.NumericTextCandidate, found, "Record 80 byte (dialek 10_1); hasil tafsiran, cocokkan dengan password asli.")
            : new(PasswordDataFormat.Unknown, Diagnostic: "Record 80 byte (dialek 10_1); sandi HS1 di offset 64 belum dikenali.");
    }

    public static PasswordAnalysis Analyze(string pin, ReadOnlySpan<byte> raw)
    {
        if (raw.Length == ShortRecordLength) return AnalyzeShort(raw);
        if (raw.Length is 56 or 68) return AnalyzeMiddle(raw);
        if (raw.Length != PasswordRecordLength)
            return new(PasswordDataFormat.Unknown, Diagnostic: $"Panjang record {raw.Length} byte; yang diharapkan {PasswordRecordLength} byte.");
        if (Layouts.IdText(raw[..32]) != pin)
            return new(PasswordDataFormat.Unknown, Diagnostic: "Header PIN tidak cocok dengan PIN user.");
        // Mesin asli (dialek 13_1) mengirim 0 di byte jenis; 10 dipakai record yang kita tulis sendiri.
        if (raw[32] is not (0 or 10))
            return new(PasswordDataFormat.Unknown, Diagnostic: $"Jenis enroll pada header {raw[32]}; seharusnya 0 atau 10.\nRecord 84 byte; PIN cocok.");

        var data = raw.Slice(PasswordDataOffset, 32);
        var decrypted = DecryptHs3760(data[..EncryptedPasswordLength]);
        var decoded = ReadNumericPassword(decrypted);
        if (decoded is not null)
            return new(PasswordDataFormat.Decrypted, decoded, "Record 84 byte; header PIN dan jenis cocok; HS3760 di offset 52 cocok.");

        // Firmware lama menyimpan sandi HS4720 sebagai integer terenkripsi 4 byte di awal field.
        // Terima format ini hanya jika sisa field kosong, supaya bytes acak tidak ditebak sebagai sandi.
        bool legacyTailIsEmpty = true;
        foreach (byte value in data[4..])
            if (value != 0) { legacyTailIsEmpty = false; break; }
        if (legacyTailIsEmpty)
        {
            var oldPassword = ReadHs4720Password(data[..4]);
            if (oldPassword is not null)
                return new(PasswordDataFormat.DecryptedLegacy, oldPassword, "Record 84 byte; header cocok; format integer HS4720 lama cocok.");
        }

        // Keep snapshots written by early rewrites readable; those stored plain ASCII instead of HS3760.
        int end = data.IndexOf((byte)0);
        if (end < 0) return Unknown(data, "tidak ada terminator teks lama.");
        foreach (byte value in data[end..])
            if (value != 0) return Unknown(data, "sisa data teks lama tidak kosong.");
        if (end == 0) return new(PasswordDataFormat.Empty, Diagnostic: "Record 84 byte; header cocok; field password kosong.");
        if (end > 8) return Unknown(data, "teks lama lebih dari 8 digit.");
        foreach (byte value in data[..end])
            if (value is < (byte)'0' or > (byte)'9') return Unknown(data, "teks lama berisi byte non-digit.");
        return new(PasswordDataFormat.NumericTextCandidate, Encoding.ASCII.GetString(data[..end]), "Header cocok; isi berupa teks lama, bukan record HS3760/HS4720.");
    }

    static PasswordAnalysis Unknown(ReadOnlySpan<byte> data, string why)
    {
        bool emptyTail = data[4..].IndexOfAnyExcept((byte)0) < 0;
        string hs4720 = emptyTail ? "tidak cocok" : "tidak dicoba karena sisa field berisi data";
        return new(PasswordDataFormat.Unknown, Diagnostic: $"Record 84 byte; header PIN cocok; jenis cocok; HS3760@52 tidak cocok; HS4720@52 {hs4720}. {why}");
    }

    static byte[] DecryptHs3760(ReadOnlySpan<byte> encrypted)
    {
        uint state = 0x307f;
        var plain = new byte[encrypted.Length];
        for (int i = 0; i < encrypted.Length; i++)
        {
            byte cipher = encrypted[i];
            plain[i] = (byte)(cipher ^ (byte)(state >> 8));
            state = unchecked(((uint)cipher + state) * 0x70e8u + 0x8bacu);
        }
        return plain;
    }

    static string? ReadNumericPassword(ReadOnlySpan<byte> plain)
    {
        int end = plain.IndexOf((byte)0);
        if (end is < 1 or > 8) return null;
        for (int i = 0; i < end; i++)
            if (plain[i] is < (byte)'0' or > (byte)'9') return null;
        return Encoding.ASCII.GetString(plain[..end]);
    }

    static string? ReadHs4720Password(ReadOnlySpan<byte> encrypted)
    {
        var plain = DecryptHs3760(encrypted); // DLL lama memakai stream cipher yang sama untuk nilai 4-byte HS4720.
        int value = BinaryPrimitives.ReadInt32LittleEndian(plain);
        return value is >= 0 and <= 99_999_999 ? value.ToString(CultureInfo.InvariantCulture) : null;
    }
}

public sealed record PasswordRead(string Pin, string Name, int Privilege, bool HasPassword, byte[]? Data, string Error = "");
public sealed record DevicePasswordRow(long DeviceId, string Device, string Pin, string Name, int Privilege,
    bool HasPassword, byte[]? Data, string FetchedAt, string AttemptedAt, string Error)
{
    public PasswordAnalysis Analysis => MachinePassword.Analyze(Pin, Data ?? []);
    public string Status => Error != "" ? (Data == null ? "Gagal dibaca" : "Gagal tarik; data lama") :
        !HasPassword ? "Tidak ada password" : Analysis.Format switch
        {
            PasswordDataFormat.Decrypted => "Password berhasil didekripsi",
            PasswordDataFormat.DecryptedLegacy => "Password berhasil didekripsi (HS4720 lama)",
            PasswordDataFormat.NumericTextCandidate => "Kandidat teks; belum diverifikasi",
            PasswordDataFormat.Empty => "Data password kosong",
            _ => "Format belum dikenali",
        };
}

public sealed partial class Store
{
    const string PasswordColumns = "p.device_id,d.name,p.pin,p.name,p.privilege,p.has_password,p.raw_data,p.fetched_at,p.attempted_at,p.error";
    static DevicePasswordRow ReadPassword(SqliteDataReader r) => new(r.GetInt64(0), r.GetString(1), r.GetString(2),
        r.GetString(3), r.GetInt32(4), r.GetInt32(5) != 0, r.IsDBNull(6) ? null : (byte[])r[6], r.GetString(7), r.GetString(8), r.GetString(9));

    public (List<DevicePasswordRow> rows, int total) DevicePasswords(long deviceId, string search = "", int limit = 50, int offset = 0)
    {
        lock (gate)
        {
            const string where = "p.device_id=@d AND (@q='' OR p.pin=@q OR p.name LIKE '%'||@q||'%')";
            var total = (int)Scalar<long>($"SELECT count(*) FROM device_password p WHERE {where}", ("@d", deviceId), ("@q", search));
            var rows = Query($@"SELECT {PasswordColumns} FROM device_password p JOIN device d ON d.id=p.device_id
                WHERE {where} ORDER BY CAST(p.pin AS INTEGER),p.pin LIMIT @lim OFFSET @off", ReadPassword,
                ("@d", deviceId), ("@q", search), ("@lim", Math.Clamp(limit, 1, 200)), ("@off", Math.Max(0, offset)));
            return (rows, total);
        }
    }

    public Dictionary<string, DevicePasswordRow> DevicePasswordMap(long deviceId)
    {
        lock (gate)
            return Query($"SELECT {PasswordColumns} FROM device_password p JOIN device d ON d.id=p.device_id WHERE p.device_id=@d",
                ReadPassword, ("@d", deviceId)).ToDictionary(r => r.Pin, StringComparer.Ordinal);
    }

    /// <summary>Ganti snapshot mesin secara atomik. Gagal baca mempertahankan data sukses sebelumnya dengan penanda data lama.</summary>
    public void SavePasswordSnapshot(long deviceId, IReadOnlyList<PasswordRead> reads)
    {
        if (reads.Select(r => r.Pin).Distinct(StringComparer.Ordinal).Count() != reads.Count)
            throw new InvalidDataException("daftar PIN mesin berisi duplikat");
        foreach (var read in reads)
            if (read.Error == "" && read.HasPassword && !MachinePassword.IsRecordLength(read.Data?.Length ?? 0))
                throw new InvalidDataException("panjang rekaman password tidak dikenal");
        lock (gate)
        {
            var previous = Query($"SELECT {PasswordColumns} FROM device_password p JOIN device d ON d.id=p.device_id WHERE p.device_id=@d",
                ReadPassword, ("@d", deviceId)).ToDictionary(r => r.Pin, StringComparer.Ordinal);
            var now = DateTime.Now.ToString(TimeFmt, System.Globalization.CultureInfo.InvariantCulture);
            using var tx = db.BeginTransaction();
            using var delete = db.CreateCommand();
            delete.Transaction = tx;
            delete.CommandText = "DELETE FROM device_password WHERE device_id=@d";
            delete.Parameters.AddWithValue("@d", deviceId);
            delete.ExecuteNonQuery();
            foreach (var read in reads)
            {
                previous.TryGetValue(read.Pin, out var old);
                bool failed = read.Error != "";
                byte[]? data = !read.HasPassword ? null : failed ? old?.Data : read.Data;
                string fetched = failed ? old?.FetchedAt ?? "" : now;
                using var insert = db.CreateCommand();
                insert.Transaction = tx;
                insert.CommandText = @"INSERT INTO device_password(device_id,pin,name,privilege,has_password,raw_data,fetched_at,attempted_at,error)
                    VALUES(@d,@p,@n,@pr,@h,@raw,@f,@a,@e)";
                insert.Parameters.AddWithValue("@d", deviceId); insert.Parameters.AddWithValue("@p", read.Pin);
                insert.Parameters.AddWithValue("@n", read.Name == "" ? old?.Name ?? "" : read.Name); insert.Parameters.AddWithValue("@pr", read.Privilege);
                insert.Parameters.AddWithValue("@h", read.HasPassword ? 1 : 0);
                insert.Parameters.AddWithValue("@raw", (object?)data ?? DBNull.Value);
                insert.Parameters.AddWithValue("@f", fetched); insert.Parameters.AddWithValue("@a", now);
                insert.Parameters.AddWithValue("@e", read.Error); insert.ExecuteNonQuery();
            }
            tx.Commit();
        }
    }
}
