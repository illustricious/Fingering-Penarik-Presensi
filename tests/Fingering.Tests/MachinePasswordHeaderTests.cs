using System.Text;
using Fingering.Core;
using Xunit;

namespace Fingering.Tests;

/// <summary>Record buatan dengan byte jenis 0, seperti yang dikirim mesin asli.</summary>
public class MachinePasswordHeaderTests
{
    [Theory]
    [InlineData("13572468")]
    [InlineData("2468")]
    [InlineData("0012")]
    public void DecryptsRecordWithZeroTypeByte(string password)
    {
        var raw = new byte[84];
        Encoding.ASCII.GetBytes("7").CopyTo(raw, 0);
        var plain = new byte[12];
        Encoding.ASCII.GetBytes(password).CopyTo(plain, 0);
        uint state = 0x307f; // sama dengan FKHS3760_EncryptPwd
        for (int i = 0; i < plain.Length; i++)
        {
            byte cipher = (byte)(plain[i] ^ (byte)(state >> 8));
            state = unchecked(((uint)cipher + state) * 0x70e8u + 0x8bacu);
            raw[52 + i] = cipher;
        }

        var result = MachinePassword.Analyze("7", raw);

        Assert.Equal(PasswordDataFormat.Decrypted, result.Format);
        Assert.Equal(password, result.Candidate);
    }
}
