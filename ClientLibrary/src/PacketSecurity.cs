using System.Collections;
using System.Security.Cryptography;
using System.Text;

namespace ClientLibrary
{
    public static class PacketSecurity
    {
        private static readonly byte[] HmacKey = Encoding.UTF8.GetBytes("12345678901234567890123456789012");
        private static readonly byte[] AesKey  = Encoding.UTF8.GetBytes("12345678901234567890123456789012");
        private static readonly byte[] AesIV   = Encoding.UTF8.GetBytes("1234567890123456");

        public static byte[] Encrypt(byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = AesKey;
                aes.IV = AesIV;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var encryptor = aes.CreateEncryptor())
                {
                    return encryptor.TransformFinalBlock(data, 0, data.Length);
                }
            }
        }

        public static byte[] Decrypt(byte[] encrypted)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = AesKey;
                aes.IV = AesIV;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var decryptor = aes.CreateDecryptor())
                {
                    return decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
                }
            }
        }

        public static byte[] HMAC(byte[] data)
        {
            using (var hmac = new HMACSHA256(HmacKey))
            {
                return hmac.ComputeHash(data);
            }
        }

        public static bool Verify(byte[] data, byte[] hash)
        {
            return StructuralComparisons.StructuralEqualityComparer.Equals(HMAC(data), hash);
        }
    }
}