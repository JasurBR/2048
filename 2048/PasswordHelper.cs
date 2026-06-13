using System;
using System.Security.Cryptography;
using System.Text;

namespace Game2048
{
    public static class PasswordHelper
    {
        /// <summary>
        /// Хеширует пароль с указанной солью (или генерирует новую соль).
        /// </summary>
        public static string HashPassword(string password, string salt = null)
        {
            if (salt == null)
                salt = GenerateSalt();

            using (SHA256 sha256 = SHA256.Create())
            {
                string saltedPassword = password + salt;
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                    builder.Append(b.ToString("x2")); // 16-ричное представление
                return builder.ToString();
            }
        }

        /// <summary>
        /// Генерирует случайную соль длиной 16 байт (Base64 строка).
        /// </summary>
        public static string GenerateSalt()
        {
            byte[] saltBytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        /// <summary>
        /// Проверяет, соответствует ли введённый пароль сохранённому хешу и соли.
        /// </summary>
        public static bool VerifyPassword(string enteredPassword, string storedHash, string salt)
        {
            string computedHash = HashPassword(enteredPassword, salt);
            return computedHash == storedHash;
        }
    }
}