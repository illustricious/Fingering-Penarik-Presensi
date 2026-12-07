namespace Fingering.Core;

public enum VerificationMethod
{
    Unknown = 0,
    Fingerprint = 1,
    Password = 2,
    Rfid = 3,
    FingerprintPassword = 4,
    FingerprintRfid = 5,
    Face = 6,
    Vein = 7,
}

public static class Verification
{
    public static string Label(this VerificationMethod method) => method switch
    {
        VerificationMethod.Fingerprint => "Fingerprint",
        VerificationMethod.Password => "Password",
        VerificationMethod.Rfid => "RFID",
        VerificationMethod.FingerprintPassword => "Fingerprint + password",
        VerificationMethod.FingerprintRfid => "Fingerprint + RFID",
        VerificationMethod.Face => "Wajah",
        VerificationMethod.Vein => "Vein",
        _ => "Tidak diketahui",
    };

    public static bool UsesPassword(this VerificationMethod method) =>
        method is VerificationMethod.Password or VerificationMethod.FingerprintPassword;
}

public sealed record PasswordUsage(string Pin, string Name, long Total, long Password, long Unknown)
{
    public double PasswordPercentage => 100.0 * Password / Total;
}
