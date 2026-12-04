using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.DTOs;
using TaskManagement.API.Entities;
using TaskManagement.API.Hubs;
using Xunit;

namespace TaskManagement.Tests;

public class TaskNotifierTests
{
    [Fact]
    public async Task NotifyAsync_ShouldPublishTaskChangedToCreatorAssigneeAndAdmins()
    {
        var hub = new Mock<IHubContext<TaskHub>>();
        var clients = new Mock<IHubClients>();
        var clientProxy = new Mock<IClientProxy>();
        hub.SetupGet(x => x.Clients).Returns(clients.Object);
        clients.Setup(x => x.Groups(It.IsAny<IReadOnlyList<string>>())).Returns(clientProxy.Object);
        clientProxy.Setup(x => x.SendCoreAsync(
                "TaskChanged",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Returns(global::System.Threading.Tasks.Task.CompletedTask);
        var notifier = new TaskNotifier(hub.Object, Mock.Of<ILogger<TaskNotifier>>());

        await notifier.NotifyAsync(CreateTask(10, 4, 8), "status-updated");

        clients.Verify(x => x.Groups(It.Is<IReadOnlyList<string>>(groups =>
            groups.Count == 3 &&
            groups.Contains("admins") &&
            groups.Contains("user-4") &&
            groups.Contains("user-8"))), Times.Once);
        clientProxy.Verify(x => x.SendCoreAsync(
            "TaskChanged",
            It.Is<object?[]>(args => args.Length == 1 && args[0]!.ToString()!.Contains("status-updated")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotifyAsync_ShouldNotThrowWhenSignalRDeliveryFails()
    {
        var hub = new Mock<IHubContext<TaskHub>>();
        var clients = new Mock<IHubClients>();
        var clientProxy = new Mock<IClientProxy>();
        hub.SetupGet(x => x.Clients).Returns(clients.Object);
        clients.Setup(x => x.Groups(It.IsAny<IReadOnlyList<string>>())).Returns(clientProxy.Object);
        clientProxy.Setup(x => x.SendCoreAsync(
                It.IsAny<string>(),
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("connection failed"));
        var notifier = new TaskNotifier(hub.Object, Mock.Of<ILogger<TaskNotifier>>());

        var exception = await Record.ExceptionAsync(() =>
            notifier.NotifyAsync(CreateTask(10, 4, null), "status-updated"));

        Assert.Null(exception);
    }

    [Fact]
    public async Task NotifyRemovedAsync_ShouldSendMetadataFreeRemovalToFormerAssignee()
    {
        var hub = new Mock<IHubContext<TaskHub>>();
        var clients = new Mock<IHubClients>();
        var clientProxy = new Mock<IClientProxy>();
        hub.SetupGet(x => x.Clients).Returns(clients.Object);
        clients.Setup(x => x.Group("user-8")).Returns(clientProxy.Object);
        clientProxy.Setup(x => x.SendCoreAsync(
                "TaskChanged",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Returns(global::System.Threading.Tasks.Task.CompletedTask);
        var notifier = new TaskNotifier(hub.Object, Mock.Of<ILogger<TaskNotifier>>());

        await notifier.NotifyRemovedAsync(8, 10);

        clientProxy.Verify(x => x.SendCoreAsync(
            "TaskChanged",
            It.Is<object?[]>(args => args.Length == 1 &&
                args[0]!.ToString()!.Contains("removed") &&
                args[0]!.ToString()!.Contains("10")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static TaskDto CreateTask(int id, int creatorId, int? assignedToId) =>
        new(id, "Task", null, TaskItemStatus.InProgress, TaskPriority.Medium, null,
            null, null, creatorId, "Creator", assignedToId, "Assignee",
            DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
}
