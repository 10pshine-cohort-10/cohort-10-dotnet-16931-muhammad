using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Extensions;
using TaskManagement.API.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/dashboard")]
public class DashboardController(ITaskService tasks) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardDto>> Summary() =>
        Ok(await tasks.GetDashboardAsync(User.ToCurrentUser()));
}