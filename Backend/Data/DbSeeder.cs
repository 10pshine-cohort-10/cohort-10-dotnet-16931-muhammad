using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Entities;
using TaskManagement.API.Helpers;

namespace TaskManagement.API.Data;

public static class DbSeeder
{
    public static async Task SeedAdminAsync(AppDbContext context, string? adminPassword)
    {
        ArgumentNullException.ThrowIfNull(context);

        // 1. Ensure Roles exist
        if (!await context.Roles.AnyAsync())
        {
            context.Roles.AddRange(
                new Role { Name = "Admin" },
                new Role { Name = "User" }
            );
            await context.SaveChangesAsync();
        }

        var adminEmail = "admin@taskmanagement.com";
        var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == adminEmail);
        var adminRole = await context.Roles.FirstAsync(r => r.Name == "Admin");

        if (adminUser == null)
        {
            if (string.IsNullOrWhiteSpace(adminPassword))
                throw new InvalidOperationException("Admin password provisioning is required when creating the administrator.");

            adminUser = new User
            {
                FullName = "System Administrator",
                Email = adminEmail,
                PasswordHash = PasswordHasher.Hash(adminPassword),
                RoleId = adminRole.Id,
                CreatedAt = DateTime.UtcNow
            };
            context.Users.Add(adminUser);
            await context.SaveChangesAsync();
        }
        else
        {
            adminUser.RoleId = adminRole.Id; // Ensure they are Admin
            await context.SaveChangesAsync();
        }
    }
}