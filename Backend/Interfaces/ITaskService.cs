using TaskManagement.API.DTOs;
using TaskManagement.API.Entities;
using TaskManagement.API.Extensions;

namespace TaskManagement.API.Interfaces;

public interface ITaskService
{
    Task<PagedResult<TaskDto>> GetAsync(TaskQuery query, CurrentUser me);
    Task<TaskDto> GetByIdAsync(int id, CurrentUser me);
    Task<TaskDto> CreateAsync(TaskUpsertDto dto, CurrentUser me);
    Task<TaskDto> UpdateAsync(int id, TaskUpsertDto dto, CurrentUser me);
    Task<TaskDto> UpdateStatusAsync(int id, TaskItemStatus status, CurrentUser me);
    Task DeleteAsync(int id, CurrentUser me);
    Task<DashboardDto> GetDashboardAsync(CurrentUser me);
    Task<byte[]> ExportCsvAsync(CurrentUser me);
    Task<int> ImportCsvAsync(Stream csv, CurrentUser me, CancellationToken cancellationToken = default);
}