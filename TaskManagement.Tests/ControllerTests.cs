using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using TaskManagement.API.Controllers;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Entities;
using TaskManagement.API.Extensions;
using TaskManagement.API.Interfaces;
using TaskManagement.API.Middleware;
using Xunit;

namespace TaskManagement.Tests;

public class ControllerTests
{
    [Fact]
    public async Task TasksController_List_ShouldReturnServiceResultForCurrentUser()
    {
        var taskService = new Mock<ITaskService>();
        var expected = new PagedResult<TaskDto>(Array.Empty<TaskDto>(), 0, 1, 10);
        taskService.Setup(x => x.GetAsync(It.IsAny<TaskQuery>(), It.IsAny<CurrentUser>()))
            .ReturnsAsync(expected);
        var controller = CreateTasksController(taskService.Object, 7);

        var result = await controller.List(new TaskQuery());

        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, response.Value);
        taskService.Verify(x => x.GetAsync(It.IsAny<TaskQuery>(),
            It.Is<CurrentUser>(user => user.Id == 7 && !user.IsAdmin)), Times.Once);
    }

    [Fact]
    public async Task TasksController_Create_ShouldReturnCreatedAtAction()
    {
        var taskService = new Mock<ITaskService>();
        var expected = TaskDto(5, "Created");
        taskService.Setup(x => x.CreateAsync(It.IsAny<TaskUpsertDto>(), It.IsAny<CurrentUser>()))
            .ReturnsAsync(expected);
        var controller = CreateTasksController(taskService.Object, 7);

        var result = await controller.Create(new TaskUpsertDto { Title = "Created" });

        var response = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal("Get", response.ActionName);
        Assert.Equal(5, response.RouteValues!["id"]);
        Assert.Same(expected, response.Value);
    }

    [Fact]
    public async Task TasksController_Delete_ShouldReturnNoContent()
    {
        var taskService = new Mock<ITaskService>();
        var controller = CreateTasksController(taskService.Object, 7);

        var result = await controller.Delete(12);

        Assert.IsType<NoContentResult>(result);
        taskService.Verify(x => x.DeleteAsync(12,
            It.Is<CurrentUser>(user => user.Id == 7)), Times.Once);
    }

    [Fact]
    public async Task AuthController_Login_ShouldReturnUnauthorizedForInvalidCredentials()
    {
        var authService = new Mock<IAuthService>();
        authService.Setup(x => x.LoginAsync(It.IsAny<LoginDto>())).ReturnsAsync((AuthResponseDto?)null);
        var controller = new AuthController(authService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-login" }
            }
        };

        var result = await controller.Login(new LoginDto
        {
            Email = "invalid@test.com",
            Password = "wrong"
        });

        var response = Assert.IsType<UnauthorizedObjectResult>(result);
        var error = Assert.IsType<ApiErrorResponse>(response.Value);
        Assert.Equal("Invalid email or password.", error.Message);
        Assert.Equal("trace-login", error.TraceId);
    }

    [Fact]
    public async Task AuthController_Register_ShouldReturnConflictForDuplicateEmail()
    {
        var authService = new Mock<IAuthService>();
        authService.Setup(x => x.RegisterAsync(It.IsAny<RegisterDto>()))
            .ReturnsAsync((AuthResponseDto?)null);
        var controller = new AuthController(authService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-register" }
            }
        };

        var result = await controller.Register(new RegisterDto
        {
            FullName = "Duplicate User",
            Email = "duplicate@test.com",
            Password = "Password123!"
        });

        var response = Assert.IsType<ConflictObjectResult>(result);
        var error = Assert.IsType<ApiErrorResponse>(response.Value);
        Assert.Equal(StatusCodes.Status409Conflict, response.StatusCode);
        Assert.Equal(StatusCodes.Status409Conflict, error.StatusCode);
        Assert.Equal("Email already registered.", error.Message);
        Assert.Equal("trace-register", error.TraceId);
    }

    [Fact]
    public async Task DashboardController_Summary_ShouldReturnDashboard()
    {
        var taskService = new Mock<ITaskService>();
        var expected = new DashboardDto(1, 2, 3, 6);
        taskService.Setup(x => x.GetDashboardAsync(It.IsAny<CurrentUser>())).ReturnsAsync(expected);
        var controller = new DashboardController(taskService.Object);
        SetUser(controller, 4, "User");

        var result = await controller.Summary();

        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, response.Value);
        taskService.Verify(x => x.GetDashboardAsync(
            It.Is<CurrentUser>(user => user.Id == 4 && !user.IsAdmin)), Times.Once);
    }

    [Fact]
    public async Task CategoriesController_List_ShouldReturnCategoriesOrderedByName()
    {
        await using var db = CreateDatabase();
        db.Categories.AddRange(
            new Category { Id = 1, Name = "Zeta" },
            new Category { Id = 2, Name = "Alpha" });
        await db.SaveChangesAsync();
        var controller = new CategoriesController(db);

        var result = await controller.List();

        var response = Assert.IsType<OkObjectResult>(result.Result);
        var categories = Assert.IsType<List<CategoryDto>>(response.Value);
        Assert.Equal(new[] { "Alpha", "Zeta" }, categories.Select(x => x.Name));
    }

    [Fact]
    public async Task UsersController_List_ShouldReturnUsersOrderedByFullName()
    {
        await using var db = CreateDatabase();
        db.Users.AddRange(
            TestUser(1, "Zoe", "zoe@test.com"),
            TestUser(2, "Adam", "adam@test.com"));
        await db.SaveChangesAsync();
        var controller = new UsersController(db);
        SetUser(controller, 1, "Admin");

        var result = await controller.List();

        var response = Assert.IsType<OkObjectResult>(result.Result);
        var users = Assert.IsType<List<UserLookupDto>>(response.Value);
        Assert.Equal(new[] { "Adam", "Zoe" }, users.Select(x => x.FullName));
    }

    [Fact]
    public async Task UsersController_Me_ShouldReturnCurrentProfile()
    {
        await using var db = CreateDatabase();
        var user = TestUser(1, "Current User", "current@test.com");
        user.Role = new Role { Id = 1, Name = "User" };
        db.Roles.Add(user.Role);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var controller = new UsersController(db);
        SetUser(controller, 1, "User");

        var result = await controller.Me();

        var response = Assert.IsType<OkObjectResult>(result.Result);
        var profile = Assert.IsType<UserProfileDto>(response.Value);
        Assert.Equal(1, profile.Id);
        Assert.Equal("User", Assert.Single(profile.Roles));
    }

    private static TasksController CreateTasksController(ITaskService service, int userId)
    {
        var controller = new TasksController(service);
        SetUser(controller, userId, "User");
        return controller;
    }

    private static void SetUser(ControllerBase controller, int id, string role)
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, id.ToString()),
                    new Claim(ClaimTypes.Role, role)
                }, "Test"))
            }
        };
    }

    private static TaskDto TaskDto(int id, string title) =>
        new(id, title, null, TaskItemStatus.Pending, TaskPriority.Medium, null,
            null, null, 7, "User", null, null, DateTime.UtcNow, DateTime.UtcNow);

    private static User TestUser(int id, string name, string email) => new()
    {
        Id = id,
        FullName = name,
        Email = email,
        PasswordHash = "hash",
        RoleId = 1
    };

    private static AppDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
