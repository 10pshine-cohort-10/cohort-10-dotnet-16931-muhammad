using System.Security.Claims;
using TaskManagement.API.Extensions;
using Xunit;

namespace TaskManagement.Tests;

public class ClaimsExtensionsTests
{
    [Fact]
    public void ToCurrentUser_ShouldReadUserIdAndAdminRole()
    {
        var principal = Principal(
            new Claim(ClaimTypes.NameIdentifier, "42"),
            new Claim(ClaimTypes.Role, "Admin"));

        var currentUser = principal.ToCurrentUser();

        Assert.Equal(42, currentUser.Id);
        Assert.True(currentUser.IsAdmin);
    }

    [Fact]
    public void ToCurrentUser_ShouldRecognizeSuperUserRole()
    {
        var principal = Principal(
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim("role", "SuperUser"));

        Assert.True(principal.ToCurrentUser().IsAdmin);
    }

    [Fact]
    public void ToCurrentUser_ShouldMarkRegularUserAsNonAdmin()
    {
        var principal = Principal(
            new Claim(ClaimTypes.NameIdentifier, "9"),
            new Claim(ClaimTypes.Role, "User"));

        var currentUser = principal.ToCurrentUser();

        Assert.Equal(9, currentUser.Id);
        Assert.False(currentUser.IsAdmin);
    }

    [Fact]
    public void GetUserId_ShouldThrow_WhenClaimIsMissingOrInvalid()
    {
        var missing = new ClaimsPrincipal(new ClaimsIdentity());
        var invalid = Principal(new Claim(ClaimTypes.NameIdentifier, "not-an-id"));

        Assert.Throws<UnauthorizedAccessException>(() => missing.GetUserId());
        Assert.Throws<UnauthorizedAccessException>(() => invalid.GetUserId());
    }

    private static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "Test"));
}
