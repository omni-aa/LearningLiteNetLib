// GameServer.Shared/PacketSecurity.cs
using System.Security.Cryptography;
using System.Text;

namespace Shared
{
    public static class PacketSecurity
    {
        // USE THE SAME KEYS AS UNITY CLIENT!
        private static readonly byte[] HmacKey = Encoding.UTF8.GetBytes("12345678901234567890123456789012");
        private static readonly byte[] AesKey = Encoding.UTF8.GetBytes("12345678901234567890123456789012");
        private static readonly byte[] AesIV = Encoding.UTF8.GetBytes("1234567890123456");
        
        public static byte[] EncryptAndSign(byte[] data)
        {
            byte[] encrypted = Encrypt(data);
            byte[] hmac = HMAC(encrypted);
            
            byte[] result = new byte[hmac.Length + encrypted.Length];
            Buffer.BlockCopy(hmac, 0, result, 0, hmac.Length);
            Buffer.BlockCopy(encrypted, 0, result, hmac.Length, encrypted.Length);
            
            return result;
        }
        
        public static bool Verify(byte[] encryptedData, byte[] signature)
        {
            byte[] expectedHmac = HMAC(encryptedData);
            return CryptographicOperations.FixedTimeEquals(expectedHmac, signature);
        }
        
        public static byte[] Decrypt(byte[] encrypted)
        {
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV = AesIV;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
        }
        
        private static byte[] Encrypt(byte[] data)
        {
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV = AesIV;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var encryptor = aes.CreateEncryptor();
            return encryptor.TransformFinalBlock(data, 0, data.Length);
        }
        
        private static byte[] HMAC(byte[] data)
        {
            using var hmac = new HMACSHA256(HmacKey);
            return hmac.ComputeHash(data);
        }
    }
}