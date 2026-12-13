using System;
using System.Security.Cryptography;
using System.Text;
using BCrypt.Net;

namespace BloodDonationApp.Data
{
    public static class PasswordHasher
    {
        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return string.Empty;
            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        public static bool Verify(string password, string hashedPassword, out bool needsRehash)
        {
            needsRehash = false;
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hashedPassword))
            {
                return false;
            }

            // Check if legacy SHA-256 hash (64 hex characters)
            if (IsLegacySha256(hashedPassword))
            {
                var legacyHash = HashSha256(password);
                if (string.Equals(legacyHash, hashedPassword, StringComparison.OrdinalIgnoreCase))
                {
                    needsRehash = true;
                    return true;
                }
                return false;
            }

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
            }
            catch
            {
                return false;
            }
        }

        public static bool Verify(string password, string hashedPassword)
        {
            return Verify(password, hashedPassword, out _);
        }

        private static bool IsLegacySha256(string hash)
        {
            if (hash.Length != 64) return false;
            foreach (char c in hash)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                {
                    return false;
                }
            }
            return true;
        }

        private static string HashSha256(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            var builder = new StringBuilder();
            foreach (var b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }
            return builder.ToString();
        }
    }
}
