using Fingering.Core;
using Xunit;

namespace Fingering.Tests;

public class InactiveTests
{
    static readonly DateTime Today = new(2026, 11, 25);

    [Fact]
    public void Find_FlagsOnlyLongSilent_AndSkipsNeverByDefault()
    {
        var punches = new[] { ("1", Today), ("2", Today.AddDays(-29)), ("3", Today.AddDays(-30)), ("3", Today.AddDays(-90)), ("4", Today.AddDays(-200)) };
        var machine = new[] { ("1", "A"), ("2", "B"), ("3", "C"), ("4", "D"), ("5", "E") };
        var r = Inactive.Find(punches, machine, Today, 30, Today);
        Assert.Equal(["4", "3"], r.Select(x => x.Pin));                 // 2 (29 hr) aman; 5 belum pernah scan -> tidak ikut
        Assert.Equal(["5", "4", "3"], Inactive.Find(punches, machine, Today, 30, Today, includeNever: true).Select(x => x.Pin));
    }

    [Fact]
    public void Find_RefusesStaleOrEmptyData()
    {
        Assert.Throws<InvalidOperationException>(() => Inactive.Find([], [("1", "A")], Today, 30, null));
        Assert.Throws<InvalidOperationException>(() => Inactive.Find([("1", Today.AddDays(-5))], [("1", "A")], Today, 30, Today.AddDays(-5)));
        Assert.Throws<ArgumentException>(() => Inactive.Find([("1", Today)], [("1", "A")], Today, 3, Today));
    }

    [Fact]
    public async Task Hub_Report_NeverWrites_Delete_NeedsPermissionAndMatchingCount()
    {
        var dir = Path.Combine(Path.GetTempPath(), "fingering-test-" + Guid.NewGuid().ToString("N"));
        using var sim = new Simulator { Records = 0, Users = 5 }.Start();
        using var store = new Store(Path.Combine(dir, "t.db"));
        using var dumps = new DumpStore(Path.Combine(dir, "dump.db"));
        var hub = new Hub(store, dumps);
        var id = store.SaveDevice(new Device { Name = "Sim", Host = "127.0.0.1", Port = sim.Port, MachineNo = sim.Machine });
        var now = DateTime.Now;
        store.InsertPunches(id, store.StartRun(id), "pull", [new("1", now.AddHours(-1), 1, 0, 0), new("2", now.AddDays(-5), 1, 0, 0), new("3", now.AddDays(-70), 1, 0, 0), new("4", now.AddDays(-45), 1, 0, 0)]);

        var rep = await WaitJob(hub.InactiveReport(id, 30));
        Assert.Equal("", rep.Error);
        Assert.Contains("2 user tidak aktif", rep.Summary);
        Assert.Equal(5, sim.Roster.Count);                                   // laporan tidak mengubah mesin

        Assert.NotEqual("", (await WaitJob(hub.DeleteInactive(id, 30, 2))).Error);   // belum diizinkan
        Assert.Equal(5, sim.Roster.Count);

        store.SetSetting("allow_users", "1");
        Assert.NotEqual("", (await WaitJob(hub.DeleteInactive(id, 30, 3))).Error);   // jumlah tidak cocok
        Assert.Equal(5, sim.Roster.Count);

        var del = await WaitJob(hub.DeleteInactive(id, 30, 2));
        Assert.Equal("", del.Error);
        Assert.Equal(["1", "2", "5"], sim.Roster.Select(r => r.Id).OrderBy(x => x));  // 3 & 4 hilang; 5 (belum pernah scan) aman
        Assert.Equal(2, store.Templates("3").Count);                                   // dicadangkan dulu
    }

    static async Task<Job> WaitJob(Job j) { for (int i = 0; i < 300 && !j.Done; i++) await Task.Delay(50); Assert.True(j.Done); return j; }
}
