using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Middleware;
using TaskManagement.API.Exceptions;
using Xunit;

namespace TaskManagement.Tests;

public class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_ShouldReturnConflictResponseForInvalidOperationException()
    {
        var middleware = CreateMiddleware(_ => throw new InvalidOperationException("secret database details"));
        var context = CreateContext("trace-500");

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        var response = await ReadResponse(context);
        Assert.Equal(StatusCodes.Status409Conflict, response.GetProperty("statusCode").GetInt32());
        Assert.Equal("The request could not be completed.", response.GetProperty("message").GetString());
        Assert.Equal("trace-500", response.GetProperty("traceId").GetString());
        Assert.DoesNotContain("secret database details", response.ToString());
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn500ForUnhandledException()
    {
        var middleware = CreateMiddleware(_ => throw new Exception("secret details"));
        var context = CreateContext("trace-500-unhandled");

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", context.Response.ContentType);
        var response = await ReadResponse(context);
        Assert.Equal(StatusCodes.Status500InternalServerError, response.GetProperty("statusCode").GetInt32());
        Assert.Equal("An unexpected error occurred. Please try again later.", response.GetProperty("message").GetString());
        Assert.DoesNotContain("secret details", response.ToString());
    }

    [Theory]
    [InlineData(typeof(KeyNotFoundException), 404)]
    [InlineData(typeof(ForbiddenAccessException), 403)]
    [InlineData(typeof(UnauthorizedAccessException), 401)]
    [InlineData(typeof(ArgumentException), 400)]
    public async Task InvokeAsync_ShouldMapKnownExceptions(Type exceptionType, int expectedStatus)
    {
        var middleware = CreateMiddleware(_ => throw (Exception)Activator.CreateInstance(exceptionType)!);
        var context = CreateContext("trace-known");

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
        var response = await ReadResponse(context);
        Assert.Equal(expectedStatus, response.GetProperty("statusCode").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(response.GetProperty("message").GetString()));
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturnDuplicateEmailMessage()
    {
        var middleware = CreateMiddleware(_ => throw new DuplicateEmailException());
        var context = CreateContext("trace-duplicate-email");

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        var response = await ReadResponse(context);
        Assert.Equal(StatusCodes.Status409Conflict, response.GetProperty("statusCode").GetInt32());
        Assert.Equal("Email already registered.", response.GetProperty("message").GetString());
        Assert.Equal("trace-duplicate-email", response.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotRethrowWhenResponseHasStarted()
    {
        var middleware = CreateMiddleware(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            throw new Exception("failure after response started");
        });
        var context = CreateContext("trace-started");
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    private static GlobalExceptionMiddleware CreateMiddleware(RequestDelegate next) =>
        new(next, Mock.Of<ILogger<GlobalExceptionMiddleware>>());

    private static DefaultHttpContext CreateContext(string traceId)
    {
        var context = new DefaultHttpContext
        {
            TraceIdentifier = traceId
        };
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<JsonElement> ReadResponse(HttpContext context)
    {
        var body = await ReadBody(context);
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<string> ReadBody(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        return await reader.ReadToEndAsync();
    }

    private sealed class StartedResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = new MemoryStream();
        public bool HasStarted => true;

        public void OnStarting(Func<object, Task> callback, object state) { }

        public void OnCompleted(Func<object, Task> callback, object state) { }
    }
}
