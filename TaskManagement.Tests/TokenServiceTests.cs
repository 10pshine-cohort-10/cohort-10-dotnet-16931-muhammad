using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using TaskManagement.API.Entities;
using TaskManagement.API.Services;
using Xunit;

namespace TaskManagement.Tests;

public class TokenServiceTests
{
    private const string Key = "this-is-a-test-signing-key-with-32-bytes";

    [Fact]
    public void CreateToken_ShouldIncludeUserClaimsAndConfiguration()
    {
        var service = CreateService();
        var user = new User
        {
            Id = 12,
            Email = "user@test.com",
            FullName = "Test User",
            Role = new Role { Name = "Admin" }
        };

        var (token, expiresAt) = service.CreateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains("test-audience", jwt.Audiences);
        Assert.Equal("12", jwt.Claims.Single(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier).Value);
        Assert.Equal(user.Email, jwt.Claims.Single(c => c.Type == System.Security.Claims.ClaimTypes.Email).Value);
        Assert.Equal(user.FullName, jwt.Claims.Single(c => c.Type == System.Security.Claims.ClaimTypes.Name).Value);
        Assert.Equal("Admin", jwt.Claims.Single(c => c.Type == System.Security.Claims.ClaimTypes.Role).Value);
        Assert.InRange(expiresAt, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
    }

    [Fact]
    public void Constructor_ShouldRejectMissingJwtKey()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "issuer",
            ["Jwt:Audience"] = "audience",
            ["Jwt:ExpiresMinutes"] = "30"
        }).Build();

        var exception = Assert.Throws<InvalidOperationException>(() => new TokenService(configuration));

        Assert.Contains("Jwt:Key", exception.Message);
    }

    [Fact]
    public void Constructor_ShouldRejectShortJwtKey()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "too-short",
            ["Jwt:Issuer"] = "issuer",
            ["Jwt:Audience"] = "audience",
            ["Jwt:ExpiresMinutes"] = "30"
        });

        var exception = Assert.Throws<InvalidOperationException>(() => new TokenService(configuration));

        Assert.Contains("at least 32 bytes", exception.Message);
    }

    [Fact]
    public void Constructor_ShouldRejectNonPositiveExpiration()
    {
        var configuration = Configuration(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = Key,
            ["Jwt:Issuer"] = "issuer",
            ["Jwt:Audience"] = "audience",
            ["Jwt:ExpiresMinutes"] = "0"
        });

        var exception = Assert.Throws<InvalidOperationException>(() => new TokenService(configuration));

        Assert.Contains("positive number", exception.Message);
    }

    [Fact]
    public void CreateToken_ShouldThrow_WhenUserIsNull()
    {
        var service = CreateService();

        Assert.Throws<ArgumentNullException>(() => service.CreateToken(null!));
    }

    private static TokenService CreateService() =>
        new(Configuration(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = Key,
            ["Jwt:Issuer"] = "test-issuer",
            ["Jwt:Audience"] = "test-audience",
            ["Jwt:ExpiresMinutes"] = "30"
        }));

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
