using TaskManagement.API.Helpers;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace TaskManagement.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ShouldCreateDifferentHashForDifferentPasswords()
    {
        var firstHash = PasswordHasher.Hash("Password123!");
        var secondHash = PasswordHasher.Hash("DifferentPassword123!");

        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public void Verify_ShouldReturnTrueForOriginalPassword()
    {
        var hash = PasswordHasher.Hash("Password123!");

        Assert.True(PasswordHasher.Verify("Password123!", hash));
    }

    [Fact]
    public void Verify_ShouldReturnFalseForWrongPassword()
    {
        var hash = PasswordHasher.Hash("Password123!");

        Assert.False(PasswordHasher.Verify("WrongPassword", hash));
    }

    [Fact]
    public void Hash_ShouldThrow_WhenPasswordIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => PasswordHasher.Hash(null!));
    }

    [Fact]
    public void Verify_ShouldThrow_WhenHashIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => PasswordHasher.Verify("password", null!));
    }

    [Fact]
    public void Verify_ShouldSupportLegacySha256Hashes()
    {
        var legacyHash = Convert.ToBase64String(SHA256.HashData(
            Encoding.UTF8.GetBytes("Password123!SALT_KEY_CHANGE_ME")));

        Assert.True(PasswordHasher.Verify("Password123!", legacyHash));
        Assert.False(PasswordHasher.Verify("WrongPassword", legacyHash));
    }
}
