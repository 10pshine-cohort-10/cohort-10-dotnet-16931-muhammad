using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Data;
using TaskManagement.API.Entities;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Extensions;
using TaskManagement.API.Services;
using Xunit;

namespace TaskManagement.Tests;

public class TaskCsvTests
{
    [Fact]
    public async Task ExportCsvAsync_ShouldEscapeValuesAndIncludeVisibleTasks()
    {
        await using var db = CreateDatabase();
        var user = AddUser(db, 1, "owner@test.com");
        db.Tasks.Add(new TaskItem
        {
            Id = 1,
            Title = "=Task, one",
            Description = "Description with \"quotes\"",
            Status = TaskItemStatus.InProgress,
            Priority = TaskPriority.High,
            CategoryId = 1,
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new TaskService(db, Mock.Of<ILogger<TaskService>>());
        var csv = Encoding.UTF8.GetString(await service.ExportCsvAsync(new CurrentUser(user.Id, false)));

        Assert.Contains("Title,Description,Status,Priority,DueDate,CategoryId,AssignedToId", csv);
        Assert.Contains("\"'=Task, one\",\"Description with \"\"quotes\"\"\",InProgress,High,", csv);
    }

    [Fact]
    public async Task ImportCsvAsync_ShouldCreateTasksForCurrentUser()
    {
        await using var db = CreateDatabase();
        var user = AddUser(db, 1, "owner@test.com");
        await db.SaveChangesAsync();
        var service = new TaskService(db, Mock.Of<ILogger<TaskService>>());
        const string csv = "Title,Description,Status,Priority,DueDate,CategoryId,AssignedToId\n" +
                           "Imported task,Imported description,Completed,Low,2030-01-02T03:04:05Z,1,1\n";

        var imported = await service.ImportCsvAsync(
            new MemoryStream(Encoding.UTF8.GetBytes(csv)),
            new CurrentUser(user.Id, false));

        var task = await db.Tasks.SingleAsync();
        Assert.Equal(1, imported);
        Assert.Equal("Imported task", task.Title);
        Assert.Equal("Imported description", task.Description);
        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.Equal(TaskPriority.Low, task.Priority);
        Assert.Equal(user.Id, task.CreatedById);
        Assert.Equal(1, task.CategoryId);
        Assert.Equal(user.Id, task.AssignedToId);
    }

    [Fact]
    public async Task ImportCsvAsync_ShouldRejectInvalidRowWithoutSavingEarlierRows()
    {
        await using var db = CreateDatabase();
        var user = AddUser(db, 1, "owner@test.com");
        await db.SaveChangesAsync();
        var service = new TaskService(db, Mock.Of<ILogger<TaskService>>());
        const string csv = "Title,Description,Status,Priority,DueDate,CategoryId,AssignedToId\n" +
                           "Valid task,,Pending,Medium,,,\n" +
                           "Invalid task,,NotAStatus,Medium,,,\n";

        await Assert.ThrowsAsync<CsvValidationException>(() => service.ImportCsvAsync(
            new MemoryStream(Encoding.UTF8.GetBytes(csv)),
            new CurrentUser(user.Id, false)));

        Assert.Empty(db.Tasks);
    }

    [Fact]
    public async Task ImportCsvAsync_ShouldRejectUnterminatedQuotedField()
    {
        await using var db = CreateDatabase();
        AddUser(db, 1, "owner@test.com");
        await db.SaveChangesAsync();
        var service = new TaskService(db, Mock.Of<ILogger<TaskService>>());
        const string csv = "Title,Description,Status,Priority,DueDate,CategoryId,AssignedToId\n" +
                           "\"Unclosed task,Description,Pending,Medium,,,\n";

        await Assert.ThrowsAsync<ArgumentException>(() => service.ImportCsvAsync(
            new MemoryStream(Encoding.UTF8.GetBytes(csv)),
            new CurrentUser(1, false)));
    }

    private static AppDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static User AddUser(AppDbContext db, int id, string email)
    {
        db.Categories.Add(new Category { Id = 1, Name = "General" });
        var user = new User
        {
            Id = id,
            FullName = "Test User",
            Email = email,
            PasswordHash = "hash",
            RoleId = 1
        };
        db.Users.Add(user);
        return user;
    }
}
