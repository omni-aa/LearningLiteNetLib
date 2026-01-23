using System.Security.Cryptography;
using System.Text;

public static class TokenService
{
    private static readonly byte[] Secret =
        Encoding.UTF8.GetBytes("SUPER_SECRET_AUTH_KEY_32_BYTES");

    public static string CreateToken(int userId, TimeSpan lifetime)
    {
        long expires = DateTimeOffset.UtcNow.Add(lifetime).ToUnixTimeSeconds();
        string payload = $"{userId}:{expires}";

        using var hmac = new HMACSHA256(Secret);
        string sig = Convert.ToBase64String(
            hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))
        );

        return $"{payload}:{sig}";
    }

    public static bool Validate(string token, out int userId)
    {
        userId = 0;
        var parts = token.Split(':');
        if (parts.Length != 3) return false;

        userId = int.Parse(parts[0]);
        long expires = long.Parse(parts[1]);
        string sig = parts[2];

        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expires)
            return false;

        string payload = $"{userId}:{expires}";
        using var hmac = new HMACSHA256(Secret);
        string expected = Convert.ToBase64String(
            hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))
        );

        return expected == sig;
    }
}