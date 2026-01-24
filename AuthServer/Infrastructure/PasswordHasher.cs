using System.Security.Cryptography;

namespace AuthServer.Infrastructure
{
    public interface IPasswordHasher
    {
        (string Hash, string Salt) CreateHash(string password);
        bool Verify(string password, string hash, string salt);
    }
    
    public class PasswordHasher : IPasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100_000;
        
        public (string Hash, string Salt) CreateHash(string password)
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(SaltSize);
            
            using var pbkdf2 = new Rfc2898DeriveBytes(
                password,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256
            );
            
            string hash = Convert.ToBase64String(pbkdf2.GetBytes(HashSize));
            string salt = Convert.ToBase64String(saltBytes);
            
            return (hash, salt);
        }
        
        public bool Verify(string password, string hash, string salt)
        {
            byte[] saltBytes = Convert.FromBase64String(salt);
            byte[] expected = Convert.FromBase64String(hash);
            
            using var pbkdf2 = new Rfc2898DeriveBytes(
                password,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256
            );
            
            byte[] actual = pbkdf2.GetBytes(HashSize);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
    }
}