using System.Collections;
using System.Security.Cryptography;
using System.Text;

namespace AuthServer.Infrastructure
{
    public interface ITokenService
    {
        string GenerateToken(int userId);
        ValueTask<(int UserId, long Expires)?> ValidateTokenAsync(string token);
    }
    
    public class TokenService : ITokenService
    {
        private readonly byte[] _secretKey;
        private readonly int _tokenLifetimeSeconds;
        
        public TokenService(IConfiguration config)
        {
            var secretKey = config["Auth:SecretKey"] 
                ?? throw new InvalidOperationException("Auth secret key not configured");
            _secretKey = Encoding.UTF8.GetBytes(secretKey);
            _tokenLifetimeSeconds = config.GetValue<int>("Auth:TokenLifetimeSeconds", 3600);
        }
        
        public string GenerateToken(int userId)
        {
            long expires = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + _tokenLifetimeSeconds;
            string payload = $"{userId}|{expires}";
            byte[] payloadBytes = Encoding.UTF8.GetBytes(payload);
            
            using var hmac = new HMACSHA256(_secretKey);
            byte[] sig = hmac.ComputeHash(payloadBytes);
            
            return $"{ToBase64Url(payloadBytes)}.{ToBase64Url(sig)}";
        }
        
        public ValueTask<(int UserId, long Expires)?> ValidateTokenAsync(string token)
        {
            try
            {
                var parts = token.Split('.');
                if (parts.Length != 2)
                    return ValueTask.FromResult<(int, long)?>(null);
                
                byte[] payloadBytes = FromBase64Url(parts[0]);
                byte[] sigBytes = FromBase64Url(parts[1]);
                
                using var hmac = new HMACSHA256(_secretKey);
                byte[] expectedSig = hmac.ComputeHash(payloadBytes);
                
                if (!StructuralComparisons.StructuralEqualityComparer.Equals(sigBytes, expectedSig))
                    return ValueTask.FromResult<(int, long)?>(null);
                
                string payload = Encoding.UTF8.GetString(payloadBytes);
                var p = payload.Split('|');
                
                if (p.Length != 2)
                    return ValueTask.FromResult<(int, long)?>(null);
                    
                int userId = int.Parse(p[0]);
                long expires = long.Parse(p[1]);
                
                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expires)
                    return ValueTask.FromResult<(int, long)?>(null);
                
                return ValueTask.FromResult<(int, long)?>((userId, expires));
            }
            catch
            {
                return ValueTask.FromResult<(int, long)?>(null);
            }
        }
        
        private static string ToBase64Url(byte[] data)
            => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        
        private static byte[] FromBase64Url(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        }
    }
}