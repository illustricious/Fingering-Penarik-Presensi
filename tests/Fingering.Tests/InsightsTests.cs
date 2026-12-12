using Fingering.Core;
using Xunit;

namespace Fingering.Tests;

public class InsightsTests
{
    [Fact]
    public void NotPresent_And_Anomalies()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "main.db");
        using var store = new Store(path);
        var a = store.SaveDevice(new Device { Name = "IGD", Host = "127.0.0.1" });
        var b = store.SaveDevice(new Device { Name = "POLI", Host = "127.0.0.2", Port = 5006 });
        store.UpsertEmployee("1", "", "Ani", 1);
        store.UpsertEmployee("2", "", "Budi", 1);
        store.UpsertEmployee("3", "", "Citra", 0);
        var d = new DateTime(2026, 12, 10);
        store.InsertPunches(a, store.StartRun(a), "pull", [
            new("1", d.AddHours(7), 1, 0, 0), new("1", d.AddHours(7).AddSeconds(40), 1, 0, 0),
            new("1", d.AddHours(7).AddMinutes(5), 1, 0, 0),
            new("4", d.AddHours(2), 1, 0, 0)]);
        store.InsertPunches(b, store.StartRun(b), "pull", [new("1", d.AddHours(7).AddMinutes(8), 1, 0, 0)]);
        // pegawai 5: 12 hari biasa jari jam 07, lalu password jam 02:30 -> janggal; pegawai 6: selalu password -> wajar
        var hist = Enumerable.Range(1, 12).Select(i => new Punch("5", d.AddDays(-i).AddHours(7), 1, 0, 0))
            .Concat(Enumerable.Range(1, 12).Select(i => new Punch("6", d.AddDays(-i).AddHours(7), 2, 0, 0))).ToList();
        hist.Add(new("5", d.AddHours(3).AddMinutes(30), 2, 0, 0)); hist.Add(new("6", d.AddHours(3).AddMinutes(30), 2, 0, 0));
        hist.Add(new("5", d.AddHours(7).AddMinutes(30), 2, 0, 0));   // password tapi jam biasa -> tidak diflag
        store.InsertPunches(a, store.StartRun(a), "pull", hist);
        var sw = store.Anomalies(d, d).Where(x => x.Kind == "Ganti metode").ToList();
        Assert.Single(sw);
        Assert.Equal("5", sw[0].Pin);
        var absent = store.NotPresent(d);
        Assert.Equal(["2"], absent.Select(x => x.Pin));   // 3 non aktif
        var kinds = store.Anomalies(d, d).Select(x => x.Kind).ToList();
        Assert.Contains("Scan ganda", kinds);
        Assert.Contains("Dua mesin", kinds);
        Assert.Contains("Di luar jam", kinds);
    }
}
