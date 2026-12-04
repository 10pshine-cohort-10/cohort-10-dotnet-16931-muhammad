using System.Text;

namespace TaskManagement.API.Helpers;

public static class PasswordHasher
{
    private const int WorkFactor = 12;
    private const string LegacySalt = "SALT_KEY_CHANGE_ME";

    public static string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
    }

    public static bool Verify(string password, string hash)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(hash);

        if (hash.StartsWith("$2", StringComparison.Ordinal))
            return BCrypt.Net.BCrypt.Verify(password, hash);

        var legacyHash = Convert.ToBase64String(
            System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(password + LegacySalt)));
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(legacyHash), Encoding.UTF8.GetBytes(hash));
    }
}