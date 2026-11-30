
using Microsoft.EntityFrameworkCore;

namespace TaskManagement.API.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            var traceId = context.TraceIdentifier;

            var status = ex switch
            {
                KeyNotFoundException => (StatusCodes.Status404NotFound, "The requested resource was not found."),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Authentication is required."),
                ArgumentException or FormatException => (StatusCodes.Status400BadRequest, "The request is invalid."),
                InvalidOperationException or DbUpdateException => (StatusCodes.Status409Conflict, "The request could not be completed."),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred. Please try again later.")
            };

            _logger.LogError(
                ex,
                "Request failed with status code {StatusCode}. TraceId: {TraceId}",
                status.Item1,
                traceId);

            if (context.Response.HasStarted)
            {
                _logger.LogWarning(
                    "Unable to write the API error response because the response has already started. TraceId: {TraceId}",
                    traceId);
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = status.Item1;

            await context.Response.WriteAsJsonAsync(
                new ApiErrorResponse(status.Item1, status.Item2, traceId),
                context.RequestAborted);
        }
    }
}
