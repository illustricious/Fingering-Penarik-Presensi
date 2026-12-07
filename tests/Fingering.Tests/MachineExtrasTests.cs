using System.Text;
using Fingering.Core;
using Xunit;

namespace Fingering.Tests;

/// <summary>SIMULATOR: membuktikan konsistensi kode, bukan perilaku mesin asli.</summary>
public class MachineExtrasTests
{
    static async Task Wait(Job job) { while (!job.Done) await Task.Delay(20); }

    [Fact]
    public void FailedAutoPullWaitsForTheInterval()
    {
        var device = new Device { Id = 1, PullIntervalMin = 15 };
        var now = new DateTime(2026, 10, 16, 8, 0, 0);
        var tried = new Dictionary<long, DateTime>();
        Assert.True(Hub.AutoRetryDue(tried, device, now));
        tried[1] = now;
        Assert.False(Hub.AutoRetryDue(tried, device, now.AddSeconds(30)));
        Assert.True(Hub.AutoRetryDue(tried, device, now.AddMinutes(15)));
    }

    [Fact]
    public async Task ReadsAdminLogAndRestoresFingersWithoutOverwriting()
    {
        using var sim = new Simulator { Users = 2 }.Start();
        var entry = new byte[MachineExtras.AdminLogSize];
        entry[1] = 3; entry[3] = 10;
        Encoding.ASCII.GetBytes("1").CopyTo(entry, 4);
        Encoding.ASCII.GetBytes("2").CopyTo(entry, 36);
        int date = (2026 - 1900) | 10 << 12, time = 16 | 8 << 5 | 30 << 10;
        BitConverter.GetBytes((ushort)date).CopyTo(entry, 0x44);
        BitConverter.GetBytes((ushort)time).CopyTo(entry, 0x46);
        sim.AdminLogData = entry;

        using var store = new Store(":memory:");
        using var dumps = new DumpStore(":memory:");
        var hub = new Hub(store, dumps);
        var device = store.SaveDevice(new Device { Host = "127.0.0.1", Port = sim.Port });

        var report = hub.AdminLogReport(device); await Wait(report);
        Assert.Equal("", report.Error);
        Assert.Contains("2026-10-16 08:30  admin 1 -> user 2  aksi=3 data=10", report.Log);

        var template = Enumerable.Range(0, MachineExtras.FingerRecordSize).Select(i => (byte)(i * 7)).ToArray();
        store.SaveTemplate("9", device, 0, template);
        var blocked = hub.RestoreFingers(device, device, "9"); await Wait(blocked);
        Assert.NotEqual("", blocked.Error);                 // izin ubah user masih mati

        store.SetSetting("allow_users", "1");
        var restore = hub.RestoreFingers(device, device, "9"); await Wait(restore);
        Assert.Equal("", restore.Error);
        var user = sim.Roster.Single(u => u.Id == "9");
        Assert.Equal(0, user.Priv);
        Assert.Equal(template[52..], user.FingerData[0][52..]);

        store.SaveTemplate("1", device, 0, template);       // PIN 1 sudah punya jari
        var overwrite = hub.RestoreFingers(device, device, "1"); await Wait(overwrite);
        Assert.Contains("tidak ditimpa", overwrite.Error);
    }
}
