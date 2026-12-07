using Fingering.Core;
using Xunit;

namespace Fingering.Tests;

public class VerificationTests
{
    [Fact]
    public void ReopeningRepairsSwappedC48RowsOnlyOnce()
    {
        var path = Path.Combine(Path.GetTempPath(), "fing-swap-" + Guid.NewGuid().ToString("N") + ".db");
        var at = new DateTime(2026, 10, 16);
        using (var store = new Store(path))
        {
            var device = store.SaveDevice(new Device { Host = "127.0.0.1" });
            store.InsertPunches(device, store.StartRun(device), "pull", [new("1", at, 2, 0x10, 0), new("2", at, 1, 0x20, 0)]);
        }
        for (int i = 0; i < 2; i++)
        {
            using var store = new Store(path);
            var rows = store.Punches(new PunchFilter()).rows.ToDictionary(r => r.Pin);
            Assert.Equal((1L, 2), (rows["1"].Verify!.Value, rows["1"].InOut));
            Assert.Equal((2L, 1), (rows["2"].Verify!.Value, rows["2"].InOut));
        }
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(path);
    }

    [Fact]
    public void HistoryAndRecapUseExistingCodesWithTheirSourceAndFilters()
    {
        using var store = new Store(":memory:");
        var first = store.SaveDevice(new Device { Host = "127.0.0.1" });
        var second = store.SaveDevice(new Device { Host = "127.0.0.2" });
        store.UpsertEmployee("01", "", "Ayu", 1);
        var day = new DateTime(2026, 10, 16);
        var pull = store.StartRun(first);
        store.InsertPunches(first, pull, "pull",
        [
            new("01", day, 1, 0, 0), new("01", day.AddSeconds(1), 2, 0, 0),
            new("01", day.AddSeconds(2), 0, 0, 0), new("01", day.AddSeconds(3), 4, 0, 0),
            new("01", day.AddSeconds(4), 6, 0, 0), new("01", day.AddSeconds(5), 99, 0, 0),
            new("01", day.AddDays(1), 2, 0, 0), new("01", day.AddSeconds(-1), 2, 0, 0),
            new("01", day.AddDays(1).AddSeconds(-1), 1, 0, 0),
        ]);
        store.InsertPunches(first, pull, "import", [new("02", day, 3, 0, 0), new("02", day.AddSeconds(1), 7, 0, 0)]);
        store.InsertPunches(first, pull, "webhook", [new("01", day.AddSeconds(6), 4, 0, 0)]);
        store.InsertPunches(first, pull, "manual", [new("01", day.AddSeconds(7), 1, 0, 0)]);
        store.InsertPunches(second, store.StartRun(second), "pull", [new("01", day, 2, 0, 0)]);

        var filter = new PunchFilter { From = "2026-10-16", To = "2026-10-16", Pin = "Ayu", DeviceId = first, Limit = 1 };
        var page = store.Punches(filter);
        Assert.Equal(9, page.total);
        Assert.Equal("2026-10-16 23:59:59", Assert.Single(page.rows).At);
        filter.Verification = VerificationMethod.Password;
        var password = Assert.Single(store.Punches(filter).rows);
        Assert.Equal(2L, password.Verify);
        Assert.True(password.Verification.UsesPassword());

        var recap = Assert.Single(store.PasswordUsageByEmployee(filter));
        Assert.Equal("01", recap.Pin);
        Assert.Equal(9L, recap.Total);
        Assert.Equal(3L, recap.Password);
        Assert.Equal(4L, recap.Unknown);
        Assert.Equal(100.0 / 3, recap.PasswordPercentage, 8);

        var unknown = store.Punches(new PunchFilter { Verification = VerificationMethod.Unknown });
        Assert.Equal(4, unknown.total);
        Assert.All(unknown.rows, row => Assert.Equal("Tidak diketahui", row.Verification.Label()));
        Assert.Equal("02", Assert.Single(store.Punches(new PunchFilter { Verification = VerificationMethod.Rfid }).rows).Pin);
        Assert.Single(store.Punches(new PunchFilter { Verification = VerificationMethod.FingerprintRfid }).rows);
        Assert.Equal(14, store.Punches(new PunchFilter()).total);
    }
}
