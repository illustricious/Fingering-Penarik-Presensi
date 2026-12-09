using System.Text;
using Fingering.Core;
using Xunit;

namespace Fingering.Tests;

public class Dialect101Tests
{
    static Simulator Sim()
    {
        var sim = new Simulator { DialectName = "10_1", Layout = "B12", Users = 0, Records = 0 }.Start();
        // Slot jari sengaja loncat; cukup banyak rekaman supaya daftar user lebih dari satu potongan 1024 byte.
        for (int i = 1; i <= 80; i++)
            sim.Roster.Add(new() { Id = i.ToString(), Name = $"Perawat {i}", Mask = (ushort)(i == 1 ? 1 : 0),
                PasswordBytes = i == 1 ? Encoding.ASCII.GetBytes("4321") : [], FingerData = new() { [1] = [1, 2], [6] = [3, 4] } });
        return sim;
    }

    [Theory]
    [InlineData("11", 24)]
    [InlineData("11_1", 24)]
    [InlineData("11_2", 24)]
    [InlineData("12", 24)]
    [InlineData("12_1", 24)]
    [InlineData("12_2", 24)]
    [InlineData("13", 36)]
    [InlineData("14", 24)]
    [InlineData("14_1", 24)]
    public async Task OtherDialects_ReadUsersNamesAndEnroll(string dialect, int header)
    {
        using var sim = new Simulator { DialectName = dialect, Users = 3, Records = 0 }.Start();
        sim.Roster[0].Mask = 2 << 3 | 1;
        sim.Roster[0].Name = "Budi";
        using var c = await FkClient.DialAsync(new FkConfig { Host = "127.0.0.1", Port = sim.Port });
        await c.Login();
        await c.Info();

        var users = await c.ReadUsers();
        Assert.Equal(["1", "2", "3"], users.Select(u => u.Id));
        Assert.Equal(2, users[0].Fingers);
        Assert.Equal("Budi", (await c.UserInfo("1", DateTime.Now)).name);
        var finger = await c.EnrollData("1", 1);
        Assert.Equal(header + 0x640, finger.Length);
        Assert.Equal(2, finger[header]);
        Assert.Equal(header + 32, (await c.EnrollData("1", 10)).Length);
    }

    [Fact]
    public async Task ReadsUsersNamesFingersAndPassword()
    {
        using var sim = Sim();
        using var c = await FkClient.DialAsync(new FkConfig { Host = "127.0.0.1", Port = sim.Port });
        await c.Login();
        await c.Info();
        Assert.Equal("10_1", c.Dialect);

        var users = await c.ReadUsers();
        Assert.Equal(80, users.Count);
        Assert.Equal([1, 6], users[0].FingerSlots);
        Assert.Equal(2, users[0].Fingers);
        Assert.Equal(1, users[0].Mask & 1);
        Assert.Equal("Perawat 80", (await c.UserInfo("80", DateTime.Now)).name);

        var finger = await c.EnrollData("2", 6);
        Assert.Equal(0x240, finger.Length);
        Assert.Equal(3, finger[64]);

        var read = MachinePassword.Analyze("1", await c.EnrollData("1", 10));
        Assert.Equal("4321", read.Candidate);
    }
}
