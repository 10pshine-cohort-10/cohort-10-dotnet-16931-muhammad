
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Exceptions;

namespace TaskManagement.API.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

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
            var validationErrors = ex is CsvValidationException csvValidation
                ? csvValidation.Errors
                : null;

            var (statusCode, message) = ex switch
            {
                KeyNotFoundException => (StatusCodes.Status404NotFound, "The requested resource was not found."),
                ForbiddenAccessException => (StatusCodes.Status403Forbidden, "You do not have permission to perform this action."),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Authentication is required."),
                ArgumentException or FormatException => (StatusCodes.Status400BadRequest, "The request is invalid."),
                DuplicateEmailException => (StatusCodes.Status409Conflict, ex.Message),
                InvalidOperationException or DbUpdateException => (StatusCodes.Status409Conflict, "The request could not be completed."),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred. Please try again later.")
            };

            _logger.LogError(
                ex,
                "Request failed with status code {StatusCode}. TraceId: {TraceId}",
                statusCode,
                traceId);

            if (context.Response.HasStarted)
            {
                _logger.LogWarning(
                    "Unable to write the API error response because the response has already started. TraceId: {TraceId}",
                    traceId);
                return;
            }

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json; charset=utf-8";

            await context.Response.WriteAsJsonAsync(
                new ApiErrorResponse(statusCode, message, traceId, validationErrors),
                context.RequestAborted);
        }
    }
}
