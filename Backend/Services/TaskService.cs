using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Entities;
using TaskManagement.API.Extensions;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Hubs;
using TaskManagement.API.Interfaces;

namespace TaskManagement.API.Services;

public class TaskService : ITaskService
{
    private readonly AppDbContext db;
    private readonly ILogger<TaskService> log;
    private readonly TaskNotifier? notifier;

    public TaskService(AppDbContext db, ILogger<TaskService> log, TaskNotifier? notifier = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(log);
        this.db = db;
        this.log = log;
        this.notifier = notifier;
    }

    private static readonly Expression<Func<TaskItem, TaskDto>> ToDto = t => new TaskDto(
        t.Id, t.Title, t.Description, t.Status, t.Priority, t.DueDate,
        t.CategoryId, t.Category != null ? t.Category.Name : null,
        t.CreatedById, t.CreatedBy.FullName,
        t.AssignedToId, t.AssignedTo != null ? t.AssignedTo.FullName : null,
        t.CreatedAt, t.UpdatedAt);

    // Admins see everything; others see tasks they created or are assigned to.
    private IQueryable<TaskItem> Visible(CurrentUser me) =>
        db.Tasks.Where(t => me.IsAdmin || t.CreatedById == me.Id || t.AssignedToId == me.Id);

    public async Task<PagedResult<TaskDto>> GetAsync(TaskQuery q, CurrentUser me)
    {
        ArgumentNullException.ThrowIfNull(q);
        var query = Visible(me).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim();
            query = query.Where(t => t.Title.Contains(s) || (t.Description != null && t.Description.Contains(s)));
        }
        if (q.Status.HasValue) query = query.Where(t => t.Status == q.Status);
        if (q.Priority.HasValue) query = query.Where(t => t.Priority == q.Priority);
        if (q.CategoryId.HasValue) query = query.Where(t => t.CategoryId == q.CategoryId);
        if (q.AssignedToId.HasValue) query = query.Where(t => t.AssignedToId == q.AssignedToId);

        var page = Math.Max(q.Page, 1);
        var size = Math.Clamp(q.PageSize, 1, 100);
        var total = await query.CountAsync();
        var offset = ((long)page - 1) * size;
        var items = offset >= total
            ? []
            : await query.OrderByDescending(t => t.UpdatedAt).ThenByDescending(t => t.Id)
                .Skip(checked((int)offset)).Take(size).Select(ToDto).ToListAsync();

        return new PagedResult<TaskDto>(items, total, page, size);
    }

    public async Task<TaskDto> GetByIdAsync(int id, CurrentUser me) =>
        await Visible(me).AsNoTracking().Where(t => t.Id == id).Select(ToDto).FirstOrDefaultAsync()
        ?? throw new KeyNotFoundException("Task not found.");

    public async Task<TaskDto> CreateAsync(TaskUpsertDto dto, CurrentUser me)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidateTitle(dto.Title);
        ValidateAssignment(dto.AssignedToId, me);
        await ValidateReferencesAsync(dto);
        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            Status = dto.Status,
            Priority = dto.Priority,
            DueDate = dto.DueDate,
            CategoryId = dto.CategoryId,
            AssignedToId = dto.AssignedToId,
            CreatedById = me.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Tasks.Add(task);
        await db.SaveChangesAsync();
        log.LogInformation("Task {TaskId} created by user {UserId}", task.Id, me.Id);
        var created = await GetByIdAsync(task.Id, me);
        await NotifyAsync(created, "created");
        return created;
    }

    public async Task<TaskDto> UpdateAsync(int id, TaskUpsertDto dto, CurrentUser me)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidateTitle(dto.Title);
        ValidateAssignment(dto.AssignedToId, me);
        var task = await FindEditableAsync(id, me);
        var previousAssignedToId = task.AssignedToId;
        await ValidateReferencesAsync(dto);

        task.Title = dto.Title.Trim();
        task.Description = dto.Description?.Trim();
        task.Status = dto.Status;
        task.Priority = dto.Priority;
        task.DueDate = dto.DueDate;
        task.CategoryId = dto.CategoryId;
        task.AssignedToId = dto.AssignedToId;
        task.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        log.LogInformation("Task {TaskId} updated by user {UserId}", id, me.Id);
        var updated = ToCommittedDto(task);
        if (previousAssignedToId.HasValue && previousAssignedToId != task.AssignedToId)
            await NotifyRemovalAsync(previousAssignedToId.Value, task.Id);
        await NotifyAsync(updated, "updated");
        return updated;
    }

    public async Task<TaskDto> UpdateStatusAsync(int id, TaskItemStatus status, CurrentUser me)
    {
        var task = await FindEditableAsync(id, me);
        task.Status = status;
        task.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        log.LogInformation("Task {TaskId} moved to {Status} by user {UserId}", id, status, me.Id);
        var updated = ToCommittedDto(task);
        await NotifyAsync(updated, "status-updated");
        return updated;
    }

    public async Task DeleteAsync(int id, CurrentUser me)
    {
        var task = await FindEditableAsync(id, me);
        var deleted = await GetByIdAsync(id, me);
        if (!me.IsAdmin && task.CreatedById != me.Id)
        {
            log.LogWarning("User {UserId} tried to delete task {TaskId} they did not create", me.Id, id);
            throw new ForbiddenAccessException("Only the creator or an admin can delete this task.");
        }
        db.Tasks.Remove(task);
        await db.SaveChangesAsync();
        log.LogInformation("Task {TaskId} deleted by user {UserId}", id, me.Id);
        await NotifyAsync(deleted, "deleted");
    }

    public async Task<DashboardDto> GetDashboardAsync(CurrentUser me)
    {
        var counts = await Visible(me).AsNoTracking()
            .GroupBy(t => t.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();

        int Of(TaskItemStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;
        return new DashboardDto(Of(TaskItemStatus.Pending), Of(TaskItemStatus.InProgress),
            Of(TaskItemStatus.Completed), counts.Sum(c => c.Count));
    }

    public async Task<byte[]> ExportCsvAsync(CurrentUser me)
    {
        var tasks = await Visible(me).AsNoTracking()
            .OrderBy(t => t.Id)
            .Select(t => new
            {
                t.Title,
                t.Description,
                t.Status,
                t.Priority,
                t.DueDate,
                t.CategoryId,
                t.AssignedToId
            })
            .ToListAsync();

        var csv = new StringBuilder();
        AppendCsvRow(csv, "Title", "Description", "Status", "Priority", "DueDate", "CategoryId", "AssignedToId");

        foreach (var task in tasks)
        {
            AppendCsvRow(csv,
                SanitizeCsvCell(task.Title),
                SanitizeCsvCell(task.Description),
                task.Status.ToString(),
                task.Priority.ToString(),
                task.DueDate?.ToString("O", CultureInfo.InvariantCulture),
                task.CategoryId?.ToString(CultureInfo.InvariantCulture),
                task.AssignedToId?.ToString(CultureInfo.InvariantCulture));
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(csv.ToString());
    }

    public async Task<int> ImportCsvAsync(Stream csv, CurrentUser me, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csv);

        using var reader = new StreamReader(csv, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var rows = ParseCsv(await reader.ReadToEndAsync(cancellationToken));
        if (rows.Count == 0)
            throw new ArgumentException("The CSV file is empty.");

        var expectedHeader = new[] { "Title", "Description", "Status", "Priority", "DueDate", "CategoryId", "AssignedToId" };
        if (rows[0].Length != expectedHeader.Length ||
            !rows[0].SequenceEqual(expectedHeader, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The CSV header must be: Title,Description,Status,Priority,DueDate,CategoryId,AssignedToId.");
        }

        var imported = new List<(TaskItem Task, int RowNumber, int? CategoryId, int? AssignedToId)>();
        for (var index = 1; index < rows.Count; index++)
        {
            var row = rows[index];
            if (row.Length == 1 && string.IsNullOrWhiteSpace(row[0]))
                continue;
            if (row.Length != expectedHeader.Length)
            throw new CsvValidationException(index + 1, "row", $"Expected {expectedHeader.Length} columns.");

            var title = row[0].Trim();
            if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
                throw new CsvValidationException(index + 1, "Title", "The title is required and must be 200 characters or fewer.");
            if (row[1].Length > 2000)
                throw new CsvValidationException(index + 1, "Description", "The description must be 2000 characters or fewer.");

            if (!Enum.TryParse<TaskItemStatus>(row[2], ignoreCase: true, out var status) ||
                !Enum.IsDefined(status))
                throw new CsvValidationException(index + 1, "Status", "The status is invalid.");
            if (!Enum.TryParse<TaskPriority>(row[3], ignoreCase: true, out var priority) ||
                !Enum.IsDefined(priority))
                throw new CsvValidationException(index + 1, "Priority", "The priority is invalid.");

            DateTime? dueDate = null;
            if (!string.IsNullOrWhiteSpace(row[4]))
            {
                if (!DateTime.TryParse(row[4], CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out var parsedDueDate))
                    throw new CsvValidationException(index + 1, "DueDate", "The due date is invalid.");
                dueDate = parsedDueDate;
            }

            var categoryId = ParseNullableInt(row[5], "category", index + 1);
            var assignedToId = ParseNullableInt(row[6], "assignee", index + 1);
            var dto = new TaskUpsertDto
            {
                Title = title,
                Description = string.IsNullOrWhiteSpace(row[1]) ? null : row[1].Trim(),
                Status = status,
                Priority = priority,
                DueDate = dueDate,
                CategoryId = categoryId,
                AssignedToId = assignedToId
            };

            var importedTask = new TaskItem
            {
                Title = dto.Title,
                Description = dto.Description,
                Status = dto.Status,
                Priority = dto.Priority,
                DueDate = dto.DueDate,
                CategoryId = dto.CategoryId,
                AssignedToId = dto.AssignedToId,
                CreatedById = me.Id,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            imported.Add((importedTask, index + 1, categoryId, assignedToId));
        }

        var categoryIds = imported.Where(item => item.CategoryId.HasValue)
            .Select(item => item.CategoryId!.Value).Distinct().ToArray();
        var assignedToIds = imported.Where(item => item.AssignedToId.HasValue)
            .Select(item => item.AssignedToId!.Value).Distinct().ToArray();
        var existingCategoryIds = await db.Categories
            .Where(category => categoryIds.Contains(category.Id))
            .Select(category => category.Id)
            .ToHashSetAsync(cancellationToken);
        var existingAssignedToIds = await db.Users
            .Where(user => assignedToIds.Contains(user.Id))
            .Select(user => user.Id)
            .ToHashSetAsync(cancellationToken);

        foreach (var item in imported)
        {
            if (item.CategoryId.HasValue && !existingCategoryIds.Contains(item.CategoryId.Value))
                throw new CsvValidationException(item.RowNumber, "CategoryId", "The selected category does not exist.");
            if (item.AssignedToId.HasValue && !existingAssignedToIds.Contains(item.AssignedToId.Value))
                throw new CsvValidationException(item.RowNumber, "AssignedToId", "The selected user does not exist.");
            if (!me.IsAdmin && item.AssignedToId.HasValue && item.AssignedToId.Value != me.Id)
                throw new CsvValidationException(item.RowNumber, "AssignedToId", "Regular users can assign tasks only to themselves.");
        }

        if (imported.Count > 0)
        {
            db.Tasks.AddRange(imported.Select(item => item.Task));
            await db.SaveChangesAsync();

            foreach (var item in imported)
            {
                var importedDto = await GetCommittedTaskAsync(item.Task.Id);
                await NotifyAsync(importedDto, "created");
            }
        }

        log.LogInformation("Imported {TaskCount} tasks for user {UserId}", imported.Count, me.Id);
        return imported.Count;
    }

    private static int? ParseNullableInt(string value, string field, int rowNumber)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && result > 0)
            return result;
        throw new CsvValidationException(rowNumber, field, $"The {field} ID is invalid.");
    }

    private async Task ValidateReferencesAsync(TaskUpsertDto dto, int rowNumber)
    {
        try
        {
            await ValidateReferencesAsync(dto);
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException($"CSV row {rowNumber}: {ex.Message}", ex);
        }
    }

    private async Task NotifyAsync(TaskDto task, string action)
    {
        if (notifier is null)
            return;

        try
        {
            await notifier.NotifyAsync(task, action);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Unable to publish task {Action} notification for task {TaskId}", action, task.Id);
        }
    }

    private static string? SanitizeCsvCell(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        var firstNonWhitespace = value.TrimStart();
        return firstNonWhitespace.Length > 0 && "=+-@".Contains(firstNonWhitespace[0])
            ? $"'{value}"
            : value;
    }

    private static void AppendCsvRow(StringBuilder csv, params string?[] values)
    {
        csv.AppendJoin(',', values.Select(EscapeCsvValue)).AppendLine();
    }

    private static string EscapeCsvValue(string? value)
    {
        value ??= string.Empty;
        return value.Contains(',', StringComparison.Ordinal) || value.Contains('"', StringComparison.Ordinal) ||
               value.Contains('\r', StringComparison.Ordinal) || value.Contains('\n', StringComparison.Ordinal)
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;
    }

    private static List<string[]> ParseCsv(string content)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;

        for (var i = 0; i < content.Length; i++)
        {
            var character = content[i];
            if (character == '"')
            {
                if (quoted && i + 1 < content.Length && content[i + 1] == '"')
                    field.Append(content[++i]);
                else
                    quoted = !quoted;
            }
            else if (character == ',' && !quoted)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if ((character == '\r' || character == '\n') && !quoted)
            {
                if (character == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                    i++;
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row.ToArray());
                row.Clear();
            }
            else
            {
                field.Append(character);
            }
        }

        if (quoted)
            throw new ArgumentException("CSV contains an unterminated quoted field.");

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row.ToArray());
        }

        return rows;
    }

    private async Task<TaskItem> FindEditableAsync(int id, CurrentUser me) =>
        await Visible(me).Include(t => t.Category).Include(t => t.CreatedBy).Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.Id == id)
        ?? throw new KeyNotFoundException("Task not found.");

    private static TaskDto ToCommittedDto(TaskItem task) => new(
        task.Id, task.Title, task.Description, task.Status, task.Priority, task.DueDate,
        task.CategoryId, task.Category?.Name, task.CreatedById, task.CreatedBy.FullName,
        task.AssignedToId, task.AssignedTo?.FullName, task.CreatedAt, task.UpdatedAt);

    private async Task<TaskDto> GetCommittedTaskAsync(int id) =>
        await db.Tasks.AsNoTracking().Where(task => task.Id == id).Select(ToDto).SingleAsync();

    private async Task NotifyRemovalAsync(int previousAssigneeId, int taskId)
    {
        if (notifier is null)
            return;

        await notifier.NotifyRemovedAsync(previousAssigneeId, taskId);
    }

    private async Task ValidateReferencesAsync(TaskUpsertDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.CategoryId.HasValue && !await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            throw new ArgumentException("The selected category does not exist.");
        if (dto.AssignedToId.HasValue && !await db.Users.AnyAsync(u => u.Id == dto.AssignedToId))
            throw new ArgumentException("The selected user does not exist.");
    }

    private static void ValidateAssignment(int? assignedToId, CurrentUser me)
    {
        if (!me.IsAdmin && assignedToId.HasValue && assignedToId.Value != me.Id)
            throw new ForbiddenAccessException("Regular users can assign tasks only to themselves.");
    }

    private static void ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("The title is required.", nameof(title));
    }
}