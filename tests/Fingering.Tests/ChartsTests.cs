using Fingering.Core;
using Xunit;

namespace Fingering.Tests;

public class ChartsTests
{
    [Fact]
    public void Charts_CountByHourDayAndFirstScan()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        using var store = new Store(Path.Combine(dir, "main.db"));
        var id = store.SaveDevice(new Device { Name = "Poli", Host = "127.0.0.1" });
        var day = new DateTime(2026, 12, 8);
        store.InsertPunches(id, store.StartRun(id), "pull",
        [
            new Punch("1", day.AddHours(7), 1, 0, 0), new Punch("1", day.AddHours(15), 1, 0, 0), new Punch("2", day.AddHours(7.5), 2, 0, 0),
        ]);

        var g = store.Charts(day.AddDays(1));
        Assert.Equal(day, g.Day);
        Assert.Equal(0, g.PresentToday);
        Assert.Equal(2, g.Hourly[7].Value);
        Assert.Equal(1, g.Hourly[15].Value);
        Assert.Equal(2, g.Arrival[7].Value);
        Assert.Equal(0, g.Arrival[15].Value);
        Assert.Equal(2, g.Daily[^2].Value);
        Assert.Equal(3, Assert.Single(g.Devices).Value);
        Assert.Equal(2, g.Methods.Count);
    }

    [Fact]
    public void OldPackedVerifyCodes_AreMappedWhenDatabaseOpens()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "main.db");
        var at = new DateTime(2026, 12, 1, 7, 0, 0);
        using (var store = new Store(path))
        {
            var id = store.SaveDevice(new Device { Name = "IGD", Host = "127.0.0.1" });
            store.InsertPunches(id, store.StartRun(id), "pull", [new("1", at, 268435456, 0, 0), new("2", at, 536870912, 0, 0), new("3", at, 12345, 0, 0)]);
        }
        using var reopened = new Store(path);
        var rows = reopened.Punches(new PunchFilter()).rows.ToDictionary(r => r.Pin);
        Assert.Equal(VerificationMethod.Fingerprint, rows["1"].Verification);
        Assert.Equal(VerificationMethod.Password, rows["2"].Verification);
        Assert.Equal(VerificationMethod.Unknown, rows["3"].Verification);
        Assert.Contains("0x3039", rows["3"].VerificationDetail);
    }
}
