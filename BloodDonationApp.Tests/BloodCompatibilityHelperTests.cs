using System.Collections.Generic;
using BloodDonationApp.Helpers;
using Xunit;

namespace BloodDonationApp.Tests
{
    public class BloodCompatibilityHelperTests
    {
        [Theory]
        [InlineData("O-", new[] { "O-" })]
        [InlineData("O+", new[] { "O-", "O+" })]
        [InlineData("A-", new[] { "O-", "A-" })]
        [InlineData("A+", new[] { "O-", "O+", "A-", "A+" })]
        [InlineData("B-", new[] { "O-", "B-" })]
        [InlineData("B+", new[] { "O-", "O+", "B-", "B+" })]
        [InlineData("AB-", new[] { "O-", "A-", "B-", "AB-" })]
        [InlineData("AB+", new[] { "O-", "O+", "A-", "A+", "B-", "B+", "AB-", "AB+" })]
        public void GetCompatibleBloodTypes_AllEightBloodTypes_ReturnExpectedCompatibleDonors(string requestedType, string[] expectedCompatible)
        {
            var result = BloodCompatibilityHelper.GetCompatibleBloodTypes(requestedType);

            Assert.Equal(expectedCompatible.Length, result.Count);
            foreach (var expected in expectedCompatible)
            {
                Assert.Contains(expected, result);
            }
        }

        [Theory]
        [InlineData("O-")]
        [InlineData("O+")]
        [InlineData("A-")]
        [InlineData("A+")]
        [InlineData("B-")]
        [InlineData("B+")]
        [InlineData("AB-")]
        [InlineData("AB+")]
        public void GetCompatibleBloodTypes_ONegativeIsUniversalDonor_CanDonateToAllBloodTypes(string recipientBloodType)
        {
            var compatibleDonors = BloodCompatibilityHelper.GetCompatibleBloodTypes(recipientBloodType);

            Assert.Contains("O-", compatibleDonors);
        }

        [Fact]
        public void GetCompatibleBloodTypes_ABPositiveIsUniversalRecipient_CanReceiveFromAllEightBloodTypes()
        {
            var allBloodTypes = new[] { "O-", "O+", "A-", "A+", "B-", "B+", "AB-", "AB+" };
            var compatibleDonors = BloodCompatibilityHelper.GetCompatibleBloodTypes("AB+");

            Assert.Equal(8, compatibleDonors.Count);
            foreach (var bloodType in allBloodTypes)
            {
                Assert.Contains(bloodType, compatibleDonors);
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void GetCompatibleBloodTypes_NullOrEmptyRequestedType_ReturnsEmptyList(string? input)
        {
            var result = BloodCompatibilityHelper.GetCompatibleBloodTypes(input!);
            Assert.NotNull(result);
            Assert.Empty(result);
        }
    }
}
