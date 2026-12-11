using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs;
using TaskManagement.API.Interfaces;
using TaskManagement.API.Middleware;
using System.Security.Claims;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        ArgumentNullException.ThrowIfNull(auth);
        _auth = auth;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var result = await _auth.RegisterAsync(dto);
        if (result is null)
        {
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Email already registered.",
                HttpContext.TraceIdentifier));
        }

        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await _auth.LoginAsync(dto);
        if (result is null)
        {
            return Unauthorized(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized,
                "Invalid email or password.",
                HttpContext.TraceIdentifier));
        }

        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize] // Requires a valid JWT token in the Authorization header
    public async Task<IActionResult> Logout()
    {
        // Extract the User ID from the JWT token claims
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (int.TryParse(userIdClaim, out int userId))
        {
            await _auth.LogoutAsync(userId);
        }

        // Always return 200 OK so the frontend knows it can clear the token
        return Ok(new { message = "Logged out successfully." });
    }
}