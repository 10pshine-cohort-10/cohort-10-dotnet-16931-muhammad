using Microsoft.AspNetCore.SignalR;
using TaskManagement.API.DTOs;

namespace TaskManagement.API.Hubs;

public class TaskNotifier
{
    private readonly IHubContext<TaskHub> _hub;
    private readonly ILogger<TaskNotifier> _log;

    public TaskNotifier(IHubContext<TaskHub> hub, ILogger<TaskNotifier> log)
    {
        ArgumentNullException.ThrowIfNull(hub);
        ArgumentNullException.ThrowIfNull(log);

        _hub = hub;
        _log = log;
    }

    public async Task NotifyAsync(TaskDto task, string action)
    {
        ArgumentNullException.ThrowIfNull(task);

        var groups = new List<string> { "admins", $"user-{task.CreatedById}" };
        if (task.AssignedToId.HasValue) groups.Add($"user-{task.AssignedToId}");

        try
        {
            await _hub.Clients.Groups(groups.Distinct().ToList())
                .SendAsync("TaskChanged", new
                {
                    action,
                    taskId = task.Id,
                    status = task.Status.ToString(),
                    title = task.Title,
                    updatedAt = task.UpdatedAt
                });
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to publish SignalR event {Action} for task {TaskId}", action, task.Id);
        }
    }

    public async Task NotifyRemovedAsync(int previousAssigneeId, int taskId)
    {
        try
        {
            await _hub.Clients.Group($"user-{previousAssigneeId}")
                .SendAsync("TaskChanged", new { action = "removed", taskId });
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Failed to publish task removal for task {TaskId}", taskId);
        }
    }
}