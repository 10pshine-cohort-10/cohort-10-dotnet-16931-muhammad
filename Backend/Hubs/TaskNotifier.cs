using Microsoft.AspNetCore.SignalR;
using TaskManagement.API.DTOs;

namespace TaskManagement.API.Hubs;

public class TaskNotifier(IHubContext<TaskHub> hub, ILogger<TaskNotifier> log)
{
    public async Task NotifyAsync(TaskDto task, string action)
    {
        var groups = new List<string> { "admins", $"user-{task.CreatedById}" };
        if (task.AssignedToId.HasValue) groups.Add($"user-{task.AssignedToId}");

        try
        {
            await hub.Clients.Groups(groups.Distinct().ToList())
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
            log.LogWarning(ex, "Failed to publish SignalR event {Action} for task {TaskId}", action, task.Id);
        }
    }
}