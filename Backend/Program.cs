
using Serilog;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.Extensions;
using TaskManagement.API.Middleware;
using TaskManagement.API.Data;
using TaskManagement.API.Hubs;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// 1. Serilog Configuration
Log.Logger = new LoggerConfiguration()
    .WriteTo.Async(a => a.Console())
    .WriteTo.Async(a => a.File(
        "Logs/log-.txt",
        rollingInterval: RollingInterval.Day))
    .CreateLogger();

try
{
    builder.Host.UseSerilog();

    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .ToDictionary(
                        entry => entry.Key,
                        entry => entry.Value!.Errors
                            .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                                ? "The value is invalid."
                                : error.ErrorMessage)
                            .ToArray());

                return new BadRequestObjectResult(new ApiErrorResponse(
                    StatusCodes.Status400BadRequest,
                    "The request is invalid.",
                    context.HttpContext.TraceIdentifier,
                    errors));
            };
        });
    builder.Services.AddEndpointsApiExplorer();

    // 2. OpenAPI + Swagger UI with JWT Auth Button
    builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token ONLY (Do not type 'Bearer ').\n\nExample: eyJhbGciOiJIUzI1NiIsInR5cCI6..."
        });

        options.AddSecurityRequirement(document =>
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] =
                    new List<string>()
            });
    });

    // 3. Application Services
    builder.Services.AddDatabase(builder.Configuration);
    builder.Services.AddJwtAuth(builder.Configuration);
    builder.Services.AddAppServices();

    // 4. SignalR Services
    builder.Services.AddSignalR();
    builder.Services.AddScoped<TaskNotifier>();

    // 5. CORS Policy
    builder.Services.AddCors(o => o.AddPolicy("Frontend", p =>
        p.WithOrigins(
             "http://localhost:5174",
             "http://localhost:5173")
         .AllowAnyHeader()
         .AllowAnyMethod()
         .AllowCredentials()));

    var app = builder.Build();

    // 6. Seed the Database on Startup
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        await DbSeeder.SeedAdminAsync(
            dbContext,
            builder.Configuration["Admin:Password"] ?? Environment.GetEnvironmentVariable("ADMIN_PASSWORD"));
    }

    // 7. Middleware Pipeline
    app.UseMiddleware<GlobalExceptionMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseSerilogRequestLogging();

    app.UseCors("Frontend");

    // app.UseHttpsRedirection();

    app.UseAuthentication();
    app.UseAuthorization();

    // 8. Map Controllers and SignalR Hub
    app.MapControllers();
    app.MapHub<TaskHub>("/hubs/tasks", options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    });

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
