using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs;
using TaskManagement.API.Extensions;

namespace TaskManagement.API.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    // Used by the "Assignee" dropdown.
    [HttpGet]
    public async Task<ActionResult<List<UserLookupDto>>> List()
    {
        var currentUser = User.ToCurrentUser();
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (!currentUser.IsAdmin)
            query = query.Where(u => u.Id == currentUser.Id);

        return Ok(await query.OrderBy(u => u.FullName)
            .Select(u => new UserLookupDto(u.Id, u.FullName, u.Email)).ToListAsync());
    }

    // Used by the Profile page.
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me()
    {
        var id = User.GetUserId();
        var u = await _db.Users.AsNoTracking().Include(x => x.Role).FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new KeyNotFoundException("User not found.");
        return Ok(new UserProfileDto(u.Id, u.FullName, u.Email, new[] { u.Role.Name }));
    }
}