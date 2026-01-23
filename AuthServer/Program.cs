using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Collections;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

const string SECRET_KEY = "SUPER_SECRET_AUTH_KEY_32_BYTES!";

// === LOGIN ENDPOINT ===
app.MapPost("/login", async (HttpContext ctx) =>
{
    var request = await JsonSerializer.DeserializeAsync<LoginRequest>(ctx.Request.Body);

    if (request == null ||
        string.IsNullOrWhiteSpace(request.Username) ||
        string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest("Invalid request");

    // 🔴 MOCK AUTH (replace with DB later)
    if (request.Username != "admin" || request.Password != "password")
        return Results.Unauthorized();

    var token = GenerateToken(request.Username);
    return Results.Ok(new LoginResponse { Token = token });
});

// === VALIDATE TOKEN ENDPOINT ===
app.MapGet("/validate", (HttpContext ctx) =>
{
    if (!ctx.Request.Headers.TryGetValue("X-Token", out var token))
        return Results.Unauthorized();

    var parts = token.ToString().Split('.');
    if (parts.Length != 2) return Results.Unauthorized();

    try
    {
        // Decode URL-safe Base64
        var payloadBytes = Convert.FromBase64String(PadBase64(parts[0].Replace('-', '+').Replace('_', '/')));
        var signatureBytes = Convert.FromBase64String(PadBase64(parts[1].Replace('-', '+').Replace('_', '/')));

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(SECRET_KEY));
        var computedSig = hmac.ComputeHash(payloadBytes);

        bool valid = StructuralComparisons.StructuralEqualityComparer.Equals(signatureBytes, computedSig);
        return Results.Ok(new { Valid = valid });
    }
    catch
    {
        return Results.Unauthorized();
    }
});

app.Run("http://0.0.0.0:8080");

// === HELPER METHODS ===
static string GenerateToken(string username)
{
    var payload = $"{username}|{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
    var payloadBytes = Encoding.UTF8.GetBytes(payload);

    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(SECRET_KEY));
    var signature = hmac.ComputeHash(payloadBytes);

    string payloadBase64 = Convert.ToBase64String(payloadBytes)
        .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    string signatureBase64 = Convert.ToBase64String(signature)
        .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    return payloadBase64 + "." + signatureBase64;
}

// Add padding for Base64 decoding
static string PadBase64(string base64)
{
    int mod = base64.Length % 4;
    if (mod > 0) base64 += new string('=', 4 - mod);
    return base64;
}

// === MODELS ===
record LoginRequest(string Username, string Password);
record LoginResponse
{
    public string Token { get; init; }
}
