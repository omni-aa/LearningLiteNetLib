using System.Text.Json;
using AuthServer.Controllers;
using AuthServer.Infrastructure;
using AuthServer.Services;

var builder = WebApplication.CreateBuilder(args);

// Load configuration
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

// Add services to the container
builder.Services.AddSingleton<IDatabaseConnectionFactory, DatabaseConnectionFactory>();
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IAuthService, AuthService>();

// Add controllers
builder.Services.AddControllers();

// Configure JSON serialization
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseRouting();
app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => 
{
    return Results.Ok(new 
    { 
        Status = "Healthy", 
        Timestamp = DateTime.UtcNow,
        Service = "AuthServer"
    });
});

// Global error handling
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        
        await context.Response.WriteAsJsonAsync(new
        {
            Error = "An internal server error occurred",
            Timestamp = DateTime.UtcNow
        });
    });
});

Console.WriteLine($"AuthServer starting on http://0.0.0.0:8080");
await app.RunAsync("http://0.0.0.0:8080");