using System.ComponentModel.DataAnnotations;
using TaskManagement.API.Entities;

namespace TaskManagement.API.DTOs;

public record TaskDto(
    int Id, string Title, string? Description, TaskItemStatus Status, TaskPriority Priority,
    DateTime? DueDate, int? CategoryId, string? CategoryName,
    int CreatedById, string CreatedByName, int? AssignedToId, string? AssignedToName,
    DateTime CreatedAt, DateTime UpdatedAt);

public class TaskUpsertDto
{
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(2000)] public string? Description { get; set; }
    [EnumDataType(typeof(TaskItemStatus))]
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Pending;
    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateTime? DueDate { get; set; }
    public int? CategoryId { get; set; }
    public int? AssignedToId { get; set; }
}

public class TaskStatusDto
{
    [EnumDataType(typeof(TaskItemStatus))]
    public TaskItemStatus Status { get; set; }
}

public class TaskQuery
{
    public string? Search { get; set; }
    public TaskItemStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public int? CategoryId { get; set; }
    public int? AssignedToId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public record DashboardDto(int Pending, int InProgress, int Completed, int Total);
public record CategoryDto(int Id, string Name);
public record UserLookupDto(int Id, string FullName, string Email);
public record UserProfileDto(int Id, string FullName, string Email, IReadOnlyList<string> Roles);