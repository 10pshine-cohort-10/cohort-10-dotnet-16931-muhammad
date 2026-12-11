using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Entities;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Extensions;
using TaskManagement.API.Services;
using Xunit;

namespace TaskManagement.Tests;

public class TaskServiceTests
{
    [Fact]
    public async Task CreateAsync_ShouldCreateTaskForCurrentUser()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.CreateAsync(new TaskUpsertDto
        {
            Title = " New task ",
            Description = " Description ",
            Priority = TaskPriority.High,
            CategoryId = 1,
            AssignedToId = 1
        }, User(1));

        var saved = await db.Tasks.SingleAsync();
        Assert.Equal(saved.Id, result.Id);
        Assert.Equal("New task", saved.Title);
        Assert.Equal("Description", saved.Description);
        Assert.Equal(1, saved.CreatedById);
        Assert.Equal(1, saved.AssignedToId);
        Assert.Equal(TaskPriority.High, saved.Priority);
    }

    [Fact]
    public async Task CreateAsync_ShouldAllowAssigningTaskToAdmin()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        db.Users.Add(new User
        {
            Id = 3,
            FullName = "System Administrator",
            Email = "admin@taskmanagement.com",
            PasswordHash = "hash",
            RoleId = 2,
            Role = new Role { Id = 2, Name = "Admin" }
        });
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.CreateAsync(new TaskUpsertDto
        {
            Title = "Task for admin",
            AssignedToId = 3
        }, User(1, true));

        Assert.Equal(3, result.AssignedToId);
        Assert.Equal("System Administrator", result.AssignedToName);
    }

    [Fact]
    public async Task GetAsync_ShouldApplySearchFiltersAndPagination()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Fix login", "authentication", TaskItemStatus.Pending, TaskPriority.High, 1, 1);
        AddTask(db, 2, "Write docs", "release notes", TaskItemStatus.Completed, TaskPriority.Low, 1, 1);
        AddTask(db, 3, "Private task", "other", TaskItemStatus.InProgress, TaskPriority.Medium, 2, 2);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.GetAsync(new TaskQuery
        {
            Search = "login",
            Status = TaskItemStatus.Pending,
            Priority = TaskPriority.High,
            Page = 1,
            PageSize = 10
        }, User(1));

        var item = Assert.Single(result.Items);
        Assert.Equal("Fix login", item.Title);
        Assert.Equal(1, result.Total);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnOnlyVisibleTasksForRegularUser()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Created task", null, TaskItemStatus.Pending, TaskPriority.Medium, 1, null);
        AddTask(db, 2, "Assigned task", null, TaskItemStatus.Pending, TaskPriority.Medium, 2, 1);
        AddTask(db, 3, "Other task", null, TaskItemStatus.Pending, TaskPriority.Medium, 2, 2);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.GetAsync(new TaskQuery { PageSize = 100 }, User(1));

        Assert.Equal(2, result.Total);
        Assert.DoesNotContain(result.Items, task => task.Title == "Other task");
    }

    [Fact]
    public async Task GetAsync_ShouldReturnAllTasksForAdmin()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "First", null, TaskItemStatus.Pending, TaskPriority.Medium, 1, null);
        AddTask(db, 2, "Second", null, TaskItemStatus.Completed, TaskPriority.High, 2, null);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.GetAsync(new TaskQuery { PageSize = 100 }, User(99, true));

        Assert.Equal(2, result.Total);
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateTaskWhenUserCanSeeIt()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Old title", null, TaskItemStatus.Pending, TaskPriority.Medium, 1, null);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.UpdateAsync(1, new TaskUpsertDto
        {
            Title = "Updated title",
            Status = TaskItemStatus.InProgress,
            Priority = TaskPriority.Critical
        }, User(1));

        Assert.Equal("Updated title", result.Title);
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
        Assert.Equal(TaskPriority.Critical, result.Priority);
    }

    [Fact]
    public async Task UpdateStatusAsync_ShouldUpdateStatus()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Task", null, TaskItemStatus.Pending, TaskPriority.Medium, 1, null);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.UpdateStatusAsync(1, TaskItemStatus.Completed, User(1));

        Assert.Equal(TaskItemStatus.Completed, result.Status);
        Assert.Equal(TaskItemStatus.Completed, (await db.Tasks.FindAsync(1))!.Status);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldThrow_WhenTaskIsNotVisible()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Other task", null, TaskItemStatus.Pending, TaskPriority.Medium, 2, 2);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetByIdAsync(1, User(1)));
    }

    [Fact]
    public async Task DeleteAsync_ShouldRejectAssignedUserWhoIsNotCreator()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Assigned task", null, TaskItemStatus.Pending, TaskPriority.Medium, 2, 1);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => service.DeleteAsync(1, User(1)));
        Assert.NotNull(await db.Tasks.FindAsync(1));
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteTaskWhenUserIsCreator()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Task", null, TaskItemStatus.Pending, TaskPriority.Medium, 1, null);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        await service.DeleteAsync(1, User(1));

        Assert.Null(await db.Tasks.FindAsync(1));
    }

    [Fact]
    public async Task GetDashboardAsync_ShouldCountVisibleStatuses()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        AddTask(db, 1, "Pending", null, TaskItemStatus.Pending, TaskPriority.Medium, 1, null);
        AddTask(db, 2, "Progress", null, TaskItemStatus.InProgress, TaskPriority.Medium, 2, 1);
        AddTask(db, 3, "Completed", null, TaskItemStatus.Completed, TaskPriority.Medium, 2, 2);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var result = await service.GetDashboardAsync(User(1));

        Assert.Equal(1, result.Pending);
        Assert.Equal(1, result.InProgress);
        Assert.Equal(0, result.Completed);
        Assert.Equal(2, result.Total);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectUnknownReferences()
    {
        await using var db = CreateDatabase();
        SeedUsersAndCategory(db);
        var service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(new TaskUpsertDto
        {
            Title = "Task",
            CategoryId = 999,
            AssignedToId = 999
        }, User(1, isAdmin: true)));
    }

    private static TaskService CreateService(AppDbContext db) =>
        new(db, Mock.Of<ILogger<TaskService>>());

    private static CurrentUser User(int id, bool isAdmin = false) => new(id, isAdmin);

    private static AppDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static void SeedUsersAndCategory(AppDbContext db)
    {
        db.Categories.Add(new Category { Id = 1, Name = "General" });
        db.Users.AddRange(
            new User { Id = 1, FullName = "User One", Email = "one@test.com", PasswordHash = "hash", RoleId = 1 },
            new User { Id = 2, FullName = "User Two", Email = "two@test.com", PasswordHash = "hash", RoleId = 1 });
    }

    private static void AddTask(AppDbContext db, int id, string title, string? description,
        TaskItemStatus status, TaskPriority priority, int createdById, int? assignedToId)
    {
        db.Tasks.Add(new TaskItem
        {
            Id = id,
            Title = title,
            Description = description,
            Status = status,
            Priority = priority,
            CreatedById = createdById,
            AssignedToId = assignedToId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
    }
}
