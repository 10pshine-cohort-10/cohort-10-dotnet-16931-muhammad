using System.Security.Claims;

namespace TaskManagement.API.Extensions;

public record CurrentUser(int Id, bool IsAdmin);

public static class ClaimsExtensions
{
    // Change these to the role names in your DbSeeder.
    private static readonly string[] AdminRoles = { "Admin", "SuperUser" };

    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id : throw new UnauthorizedAccessException("Invalid token.");

    public static IReadOnlyList<string> GetRoles(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
            .Select(c => c.Value)
            .ToList();
    }

    public static CurrentUser ToCurrentUser(this ClaimsPrincipal user) =>
        new(user.GetUserId(), user.GetRoles().Any(r => AdminRoles.Contains(r)));
}