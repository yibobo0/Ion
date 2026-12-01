using System.Security.Cryptography;
using System.Text;

namespace Ion.Core.Security
{
    /// <summary>
    /// 基于 PBKDF2-SHA256 的密码哈希，数据库中只保存哈希值与盐，不保存明文。
    /// </summary>
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 120_000;

        public static (string Hash, string Salt) Create(string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
        }

        public static bool Verify(string password, string? saltBase64, string? hashBase64)
        {
            if (string.IsNullOrWhiteSpace(password)
                || string.IsNullOrWhiteSpace(saltBase64)
                || string.IsNullOrWhiteSpace(hashBase64))
            {
                return false;
            }

            byte[] salt;
            byte[] expected;

            try
            {
                salt = Convert.FromBase64String(saltBase64);
                expected = Convert.FromBase64String(hashBase64);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                expected.Length);

            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
    }
}
