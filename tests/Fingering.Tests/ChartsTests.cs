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
}
