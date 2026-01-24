using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using MySql.Data.MySqlClient;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// ==========================
// CONFIG
// ==========================
const string secretKey = "SUPER_SECRET_AUTH_KEY_32_BYTES!";
const int tokenLifetimeSeconds = 60 * 60; // 1 hour
const string connectionString =
    "Server=127.0.0.1;Port=3306;Database=mmo_auth;User=root;Password=root;";

// ==========================
// REGISTER
// ==========================
app.MapPost("/register", async (HttpContext ctx) =>
{
    var req = await JsonSerializer.DeserializeAsync<AuthRequest>(ctx.Request.Body);
    if (req == null || string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
        return Results.BadRequest("Invalid request");

    if (await GetUserByUsername(req.Username) != null)
        return Results.Conflict("Username already exists");

    PasswordHasher.CreateHash(req.Password, out string hash, out string salt);
    int userId = await CreateUser(req.Username, hash, salt);

    return Results.Ok(new { UserId = userId });
});

// ==========================
// LOGIN
// ==========================
app.MapPost("/login", async (HttpContext ctx) =>
{
    var req = await JsonSerializer.DeserializeAsync<AuthRequest>(ctx.Request.Body);
    if (req == null || string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
        return Results.BadRequest("Invalid request");

    var user = await GetUserByUsername(req.Username);
    if (user == null)
        return Results.Unauthorized();

    if (!PasswordHasher.Verify(req.Password, user.PasswordHash, user.PasswordSalt))
        return Results.Unauthorized();

    string token = GenerateToken(user.Id);
    return Results.Ok(new LoginResponse(token));
});

// ==========================
// TOKEN VALIDATION
// ==========================
app.MapGet("/validate", (HttpContext ctx) =>
{
    if (!ctx.Request.Headers.TryGetValue("X-Token", out var tokenHeader))
        return Results.Unauthorized();

    var payload = ValidateToken(tokenHeader!);
    if (payload == null)
        return Results.Ok(new { Valid = false });

    return Results.Ok(new { Valid = true, UserId = payload.Value.UserId });
});

// ==========================
app.Run("http://0.0.0.0:8080");

// =======================================================
// DATABASE
// =======================================================
async Task<User?> GetUserByUsername(string username)
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    var cmd = new MySqlCommand(
        "SELECT id, username, password_hash, password_salt FROM users WHERE username=@u",
        conn
    );
    cmd.Parameters.AddWithValue("@u", username);

    await using var r = await cmd.ExecuteReaderAsync();
    if (!await r.ReadAsync())
        return null;

    return new User
    {
        Id = r.GetInt32(r.GetOrdinal("id")),
        Username = r.GetString(r.GetOrdinal("username")),
        PasswordHash = r.GetString(r.GetOrdinal("password_hash")),
        PasswordSalt = r.GetString(r.GetOrdinal("password_salt"))
    };

}

async Task<int> CreateUser(string username, string hash, string salt)
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();

    var cmd = new MySqlCommand(
        @"INSERT INTO users (username, password_hash, password_salt, created_at)
          VALUES (@u,@h,@s,NOW());
          SELECT LAST_INSERT_ID();",
        conn
    );

    cmd.Parameters.AddWithValue("@u", username);
    cmd.Parameters.AddWithValue("@h", hash);
    cmd.Parameters.AddWithValue("@s", salt);

    return Convert.ToInt32(await cmd.ExecuteScalarAsync());
}

// =======================================================
// TOKEN LOGIC
// =======================================================
string GenerateToken(int userId)
{
    long expires = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + tokenLifetimeSeconds;
    string payload = $"{userId}|{expires}";
    byte[] payloadBytes = Encoding.UTF8.GetBytes(payload);

    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
    byte[] sig = hmac.ComputeHash(payloadBytes);

    return $"{ToBase64Url(payloadBytes)}.{ToBase64Url(sig)}";
}

(int UserId, long Expires)? ValidateToken(string token)
{
    var parts = token.Split('.');
    if (parts.Length != 2)
        return null;

    byte[] payloadBytes = FromBase64Url(parts[0]);
    byte[] sigBytes = FromBase64Url(parts[1]);

    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
    byte[] expectedSig = hmac.ComputeHash(payloadBytes);

    if (!StructuralComparisons.StructuralEqualityComparer.Equals(sigBytes, expectedSig))
        return null;

    string payload = Encoding.UTF8.GetString(payloadBytes);
    var p = payload.Split('|');

    int userId = int.Parse(p[0]);
    long expires = long.Parse(p[1]);

    if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expires)
        return null;

    return (userId, expires);
}

static string ToBase64Url(byte[] data) =>
    Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

static byte[] FromBase64Url(string s)
{
    s = s.Replace('-', '+').Replace('_', '/');
    return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
}

// =======================================================
// PASSWORD HASHER (PBKDF2)
// =======================================================
static class PasswordHasher
{
    public static void CreateHash(string password, out string hash, out string salt)
    {
        byte[] saltBytes = RandomNumberGenerator.GetBytes(16);

        using var pbkdf2 = new Rfc2898DeriveBytes(
            password,
            saltBytes,
            100_000,
            HashAlgorithmName.SHA256
        );

        hash = Convert.ToBase64String(pbkdf2.GetBytes(32));
        salt = Convert.ToBase64String(saltBytes);
    }

    public static bool Verify(string password, string hash, string salt)
    {
        byte[] saltBytes = Convert.FromBase64String(salt);
        byte[] expected = Convert.FromBase64String(hash);

        using var pbkdf2 = new Rfc2898DeriveBytes(
            password,
            saltBytes,
            100_000,
            HashAlgorithmName.SHA256
        );

        byte[] actual = pbkdf2.GetBytes(32);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}

// =======================================================
// MODELS
// =======================================================
record AuthRequest(string Username, string Password);
record LoginResponse(string Token);

class User
{
    public int Id { get; init; }
    public string Username { get; init; } = "";
    public string PasswordHash { get; init; } = "";
    public string PasswordSalt { get; init; } = "";
}
