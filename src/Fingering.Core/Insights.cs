using System.Globalization;

namespace Fingering.Core;

public sealed record AbsentRow(string Pin, string Name, string Group, string LastSeen);
public sealed record AnomalyRow(string Kind, string Pin, string Name, string At, string Detail);

/// <summary>Pantauan harian: siapa belum presensi dan pola presensi yang janggal. Semua dihitung dari log lokal (baca-saja).</summary>
public sealed partial class Store
{
    /// <summary>Pegawai aktif yang belum punya log pada hari <paramref name="day"/>.</summary>
    public List<AbsentRow> NotPresent(DateTime day)
    {
        var a = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var b = day.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        lock (gate)
            return Query(@"SELECT e.pin,e.name,COALESCE(e.grup,''),COALESCE((SELECT max(punched_at) FROM punch p WHERE p.pin=e.pin AND p.punched_at<@a),'')
                FROM employee e WHERE e.status=1
                  AND NOT EXISTS (SELECT 1 FROM punch p WHERE p.pin=e.pin AND p.punched_at>=@a AND p.punched_at<@b)
                ORDER BY e.name COLLATE NOCASE, e.pin",
                r => new AbsentRow(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3)), ("@a", a), ("@b", b));
    }

    /// <summary>
    /// Pola janggal pada rentang tanggal: scan ganda berdekatan (&lt; <paramref name="doubleMinutes"/> menit), scan di dua mesin
    /// berbeda dalam waktu dekat, scan di luar jam wajar, dan "ganti metode": orang yang biasanya memakai jari (&gt;= 80% dari
    /// riwayat 90 hari sebelum rentang, minimal 10 log) tiba-tiba memakai password pada jam yang tidak pernah ia pakai (±90 menit).
    /// Orang yang memang selalu memakai password tidak dianggap janggal.
    /// Ini petunjuk untuk diperiksa manusia, bukan bukti kecurangan.
    /// </summary>
    public List<AnomalyRow> Anomalies(DateTime from, DateTime to, int doubleMinutes = 3, int nearMachineMinutes = 10,
        int earlyHour = 4, int lateHour = 22)
    {
        var inv = CultureInfo.InvariantCulture;
        var rows = new List<(string pin, string name, DateTime at, string dev, VerificationMethod m)>();
        lock (gate)
            rows = Query($@"SELECT p.pin,COALESCE(e.name,''),p.punched_at,d.name,({VerificationSql}) {PunchFrom}
                WHERE p.punched_at>=@a AND p.punched_at<@b ORDER BY p.pin,p.punched_at",
                r => (r.GetString(0), r.GetString(1), DateTime.ParseExact(r.GetString(2), "yyyy-MM-dd HH:mm:ss", inv), r.GetString(3), (VerificationMethod)r.GetInt32(4)),
                ("@a", from.AddDays(-90).ToString("yyyy-MM-dd", inv)), ("@b", to.AddDays(1).ToString("yyyy-MM-dd", inv)));
        var res = new List<AnomalyRow>();
        string T(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss", inv);
        foreach (var g in rows.GroupBy(r => r.pin))
        {
            var all = g.OrderBy(r => r.at).ToList();
            var history = all.Where(r => r.at < from).ToList();
            var list = all.Where(r => r.at >= from).ToList();
            bool fingerPerson = history.Count >= 10 && history.Count(r => r.m is VerificationMethod.Fingerprint) >= history.Count * 0.8;
            static int Minutes(DateTime d) => d.Hour * 60 + d.Minute;
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r.at.Hour < earlyHour || r.at.Hour >= lateHour)
                    res.Add(new("Di luar jam", r.pin, r.name, T(r.at), $"scan jam {r.at:HH:mm} di {r.dev}"));
                if (i == 0) continue;
                var prev = list[i - 1];
                var gap = (r.at - prev.at).TotalMinutes;
                if (prev.dev != r.dev && gap < nearMachineMinutes)
                    res.Add(new("Dua mesin", r.pin, r.name, T(r.at), $"{prev.dev} lalu {r.dev} hanya selang {gap:0.#} menit"));
                else if (prev.dev == r.dev && gap < doubleMinutes)
                    res.Add(new("Scan ganda", r.pin, r.name, T(r.at), $"selang {gap * 60:0} detik dari scan sebelumnya di {r.dev}"));
            }
            if (fingerPerson)
                foreach (var r in list.Where(r => r.m is VerificationMethod.Password or VerificationMethod.FingerprintPassword))
                {
                    int usual = history.Count(h => Math.Abs(Minutes(h.at) - Minutes(r.at)) <= 90);
                    if (usual == 0)
                        res.Add(new("Ganti metode", r.pin, r.name, T(r.at), $"biasanya jari ({history.Count(h => h.m == VerificationMethod.Fingerprint) * 100 / history.Count}%), kali ini password jam {r.at:HH:mm} yang tak pernah ia pakai"));
                }
        }
        return [.. res.OrderByDescending(r => r.At)];
    }
}
