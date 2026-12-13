using System;
using System.Security.Cryptography;
using System.Text;
using BloodDonationApp.Data;
using Xunit;

namespace BloodDonationApp.Tests
{
    public class PasswordHasherTests
    {
        private static string GenerateLegacySha256(string input)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            var sb = new StringBuilder();
            foreach (var b in bytes)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }

        [Fact]
        public void HashPassword_SamePasswordHashedTwice_ProducesDifferentValuesDueToRandomSalting()
        {
            // Arrange
            const string password = "TestPassword@123!";

            // Act
            var hash1 = PasswordHasher.HashPassword(password);
            var hash2 = PasswordHasher.HashPassword(password);

            // Assert
            Assert.NotEmpty(hash1);
            Assert.NotEmpty(hash2);
            Assert.NotEqual(hash1, hash2);
        }

        [Theory]
        [InlineData("CorrectPassword1")]
        [InlineData("AnotherSuperSecretKey@99")]
        [InlineData("admin123")]
        public void Verify_ValidPasswordAndBcryptHash_ReturnsTrue(string password)
        {
            // Arrange
            var hash = PasswordHasher.HashPassword(password);

            // Act
            var isValid = PasswordHasher.Verify(password, hash);
            var isValidWithFlag = PasswordHasher.Verify(password, hash, out bool needsRehash);

            // Assert
            Assert.True(isValid);
            Assert.True(isValidWithFlag);
            Assert.False(needsRehash, "BCrypt hash should not require rehash.");
        }

        [Fact]
        public void Verify_IncorrectPassword_ReturnsFalse()
        {
            // Arrange
            var hash = PasswordHasher.HashPassword("CorrectPassword");

            // Act
            var isValid = PasswordHasher.Verify("WrongPassword", hash);

            // Assert
            Assert.False(isValid);
        }

        [Fact]
        public void Verify_LegacySha256Hash_IsAcceptedAndFlaggedForUpgrade()
        {
            // Arrange: Generate an old 64-character unsalted SHA-256 hash
            const string password = "LegacyDonorPassword#2024";
            var oldSha256Hash = GenerateLegacySha256(password);

            Assert.Equal(64, oldSha256Hash.Length);

            // Act: Verify legacy hash
            var isValid = PasswordHasher.Verify(password, oldSha256Hash, out bool needsRehash);

            // Assert: Legacy password is recognized and flagged for rehash
            Assert.True(isValid, "Legacy SHA-256 hash should be accepted.");
            Assert.True(needsRehash, "Legacy SHA-256 hash should be flagged for upgrade (needsRehash = true).");

            // Simulate the seamless upgrade to BCrypt upon successful verification
            var upgradedBcryptHash = PasswordHasher.HashPassword(password);
            var isUpgradedValid = PasswordHasher.Verify(password, upgradedBcryptHash, out bool upgradedNeedsRehash);

            Assert.True(isUpgradedValid);
            Assert.False(upgradedNeedsRehash, "Upgraded BCrypt hash should not require further rehash.");
        }

        [Fact]
        public void Verify_LegacySha256Hash_WithWrongPassword_ReturnsFalse()
        {
            const string password = "CorrectLegacyPassword";
            var oldSha256Hash = GenerateLegacySha256(password);

            var isValid = PasswordHasher.Verify("IncorrectPassword", oldSha256Hash, out bool needsRehash);

            Assert.False(isValid);
            Assert.False(needsRehash);
        }
    }
}
