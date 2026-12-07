namespace Fingering.Core;

/// <summary>User di mesin yang diduga sudah tidak aktif (tidak ada scan sama sekali selama N hari).</summary>
public sealed record InactiveUser(string Pin, string Name, DateTime? LastScan, int DaysSince);

public static class Inactive
{
    /// <summary>Data log dianggap basi bila log terakhir di database lebih tua dari ini (hari); mencegah semua orang tampak "tidak aktif".</summary>
    public const int MaxStaleDays = 2;

    /// <summary>
    /// Mencari PIN di <paramref name="machinePins"/> yang scan terakhirnya (di mesin MANA PUN) sudah >= <paramref name="days"/> hari lalu.
    /// PIN yang belum pernah scan di database TIDAK ikut (bisa pegawai baru) kecuali <paramref name="includeNever"/>.
    /// Melempar bila data log tidak segar (tarik log dulu), supaya tidak salah menandai orang aktif.
    /// </summary>
    public static List<InactiveUser> Find(
        IEnumerable<(string pin, DateTime at)> punches,
        IEnumerable<(string pin, string name)> machinePins,
        DateTime today, int days, DateTime? lastLogDate, bool includeNever = false)
    {
        if (days < 7) throw new ArgumentException("batas hari terlalu pendek (minimal 7)");
        if (lastLogDate is null) throw new InvalidOperationException("database belum punya log presensi; tarik log dulu");
        if ((today.Date - lastLogDate.Value.Date).TotalDays > MaxStaleDays)
            throw new InvalidOperationException($"log terakhir di database {lastLogDate:yyyy-MM-dd}, sudah basi (> {MaxStaleDays} hari); tarik log dari semua mesin dulu");

        var last = new Dictionary<string, DateTime>();
        foreach (var (pin, at) in punches)
            if (!last.TryGetValue(pin, out var cur) || at > cur) last[pin] = at;

        var res = new List<InactiveUser>();
        foreach (var (pin, name) in machinePins)
        {
            if (last.TryGetValue(pin, out var at))
            {
                var gap = (int)(today.Date - at.Date).TotalDays;
                if (gap >= days) res.Add(new InactiveUser(pin, name, at, gap));
            }
            else if (includeNever) res.Add(new InactiveUser(pin, name, null, int.MaxValue));
        }
        return [.. res.OrderByDescending(r => r.DaysSince).ThenBy(r => r.Pin, StringComparer.Ordinal)];
    }
}
