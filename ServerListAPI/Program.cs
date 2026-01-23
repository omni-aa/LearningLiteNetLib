using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var gameServers = new[]
{
    new GameServerInfo { Id = 1, Name = "Shard 1", IP = "127.0.0.1", Port = 9050 },
    new GameServerInfo { Id = 2, Name = "Shard 2", IP = "127.0.0.1", Port = 9051 }
};

app.MapGet("/servers", (HttpContext ctx) =>
{
    // Optional: Check for token header
    if (!ctx.Request.Headers.TryGetValue("X-Token", out var token))
        return Results.Unauthorized();

    // Normally you'd validate the token here
    return Results.Ok(gameServers);
});

app.Run("http://0.0.0.0:8081");

record GameServerInfo
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string IP { get; init; } = "";
    public int Port { get; init; }
}