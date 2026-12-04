namespace TaskManagement.API.Middleware;

public sealed record ApiErrorResponse(
    int StatusCode,
    string Message,
    string TraceId,
    IReadOnlyDictionary<string, string[]>? Errors = null);
