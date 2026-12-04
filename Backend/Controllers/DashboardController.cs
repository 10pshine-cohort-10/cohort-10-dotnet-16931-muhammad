using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Extensions;
using TaskManagement.API.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly ITaskService _tasks;

    public DashboardController(ITaskService tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        _tasks = tasks;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardDto>> Summary() =>
        Ok(await _tasks.GetDashboardAsync(User.ToCurrentUser()));
}