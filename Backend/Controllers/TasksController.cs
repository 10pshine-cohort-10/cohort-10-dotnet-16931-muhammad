using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Extensions;
using TaskManagement.API.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;

    public TasksController(ITaskService tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        _tasks = tasks;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TaskDto>>> List([FromQuery] TaskQuery query) =>
        Ok(await _tasks.GetAsync(query, User.ToCurrentUser()));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDto>> Get(int id) =>
    Ok(await _tasks.GetByIdAsync(id, User.ToCurrentUser()));

    [HttpGet("export")]
    public async Task<IActionResult> Export() =>
        File(await _tasks.ExportCsvAsync(User.ToCurrentUser()), "text/csv", "tasks.csv");

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Import(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "A non-empty CSV file is required." });
        if (!string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Only .csv files can be imported." });
        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "The CSV file cannot exceed 5 MB." });

        await using var stream = file.OpenReadStream();
        var importedCount = await _tasks.ImportCsvAsync(stream, User.ToCurrentUser(), HttpContext.RequestAborted);
        return Ok(new { importedCount });
    }

    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(TaskUpsertDto dto)
    {
        var created = await _tasks.CreateAsync(dto, User.ToCurrentUser());
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskDto>> Update(int id, TaskUpsertDto dto) =>
    Ok(await _tasks.UpdateAsync(id, dto, User.ToCurrentUser()));

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<TaskDto>> UpdateStatus(int id, TaskStatusDto dto) =>
    Ok(await _tasks.UpdateStatusAsync(id, dto.Status, User.ToCurrentUser()));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _tasks.DeleteAsync(id, User.ToCurrentUser());
        return NoContent();
    }


}