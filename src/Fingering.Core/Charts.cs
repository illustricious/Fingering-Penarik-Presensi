using System.Globalization;

namespace Fingering.Core;

public sealed record ChartPoint(string Label, int Value, string Detail = "");

/// <summary>Angka untuk grafik dasbor. Hari = hari ini, atau hari terakhir yang punya log bila hari ini masih kosong.</summary>
public sealed record DashboardCharts(DateTime Day, int PresentToday, List<ChartPoint> Hourly, List<ChartPoint> Daily,
    List<ChartPoint> Arrival, List<ChartPoint> Methods, List<ChartPoint> Devices);

public sealed partial class Store
{
    public DashboardCharts Charts(DateTime today)
    {
        var inv = CultureInfo.InvariantCulture;
        string D(DateTime d) => d.ToString("yyyy-MM-dd", inv);
        lock (gate)
        {
            var last = Query("SELECT max(punched_at) FROM punch WHERE punched_at < @b", r => r.IsDBNull(0) ? "" : r.GetString(0),
                ("@b", D(today.AddDays(1)))).First();
            var day = last == "" ? today.Date : DateTime.ParseExact(last[..10], "yyyy-MM-dd", inv);
            Dictionary<string, int> Group(string sql, params (string, object?)[] p) =>
                Query(sql, r => (r.GetString(0), r.GetInt32(1)), p).ToDictionary(x => x.Item1, x => x.Item2);
            (string, object?)[] Range(DateTime from, DateTime to) => [("@a", D(from)), ("@b", D(to.AddDays(1)))];
            const string within = "punched_at >= @a AND punched_at < @b";

            var hours = Group($"SELECT substr(punched_at,12,2), count(*) FROM punch WHERE {within} GROUP BY 1", Range(day, day));
            var hourly = Enumerable.Range(0, 24).Select(h => new ChartPoint($"{h:00}", hours.GetValueOrDefault($"{h:00}"))).ToList();

            var from = today.Date.AddDays(-13);
            var days = Group($"SELECT substr(punched_at,1,10), count(DISTINCT pin) FROM punch WHERE {within} GROUP BY 1", Range(from, today));
            var daily = Enumerable.Range(0, 14).Select(i => from.AddDays(i))
                .Select(d => new ChartPoint(d.ToString("dd/MM", inv), days.GetValueOrDefault(D(d)))).ToList();

            var month = today.Date.AddDays(-29);
            var first = Group($@"SELECT h, count(*) FROM (SELECT substr(min(punched_at),12,2) h FROM punch WHERE {within}
                GROUP BY pin, substr(punched_at,1,10)) GROUP BY h", Range(month, today));
            var arrival = Enumerable.Range(0, 24).Select(h => new ChartPoint($"{h:00}", first.GetValueOrDefault($"{h:00}"))).ToList();

            var methods = Query($"SELECT verify_mode, count(*) FROM punch WHERE {within} GROUP BY 1 ORDER BY 2 DESC",
                r => new ChartPoint(((VerificationMethod)r.GetInt32(0)).Label(), r.GetInt32(1)), Range(month, today));
            var devices = Query($@"SELECT d.name, count(*) FROM punch p JOIN device d ON d.id=p.device_id WHERE {within}
                GROUP BY d.id ORDER BY 2 DESC", r => new ChartPoint(r.GetString(0), r.GetInt32(1)), Range(month, today));

            var present = (int)Scalar<long>($"SELECT count(DISTINCT pin) FROM punch WHERE {within}", Range(today, today));
            return new(day, present, hourly, daily, arrival, methods, devices);
        }
    }
}
