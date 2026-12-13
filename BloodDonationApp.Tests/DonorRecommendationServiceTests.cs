using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using BloodDonationApp.Data;
using BloodDonationApp.Hubs;
using BloodDonationApp.Models;
using BloodDonationApp.Services;

namespace BloodDonationApp.Tests
{
    public class DonorRecommendationServiceTests
    {
        private ApplicationDbContext CreateInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task GetRecommendationsAsync_ExactMatch_ScoresHigherThanCompatibleMatch()
        {
            // Arrange
            using var context = CreateInMemoryDbContext();
            var mockHub = new Mock<IHubContext<NotificationHub>>();
            var mockMaps = new Mock<IGoogleMapsService>();
            mockMaps.Setup(m => m.CalculateDistance(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<double>(), It.IsAny<double>()))
                    .Returns(5.0); // same city proximity

            var bloodRequest = new BloodRequest
            {
                Id = 1,
                PatientName = "Jane Doe",
                BloodType = "A+",
                Units = 2,
                Hospital = "Memorial Hospital",
                City = "Springfield",
                UrgencyLevel = UrgencyLevel.Urgent,
                Status = RequestStatus.Open,
                CreatedAt = DateTime.UtcNow,
                RequiredDate = DateTime.UtcNow.AddDays(2),
                Latitude = 39.78,
                Longitude = -89.65
            };
            context.BloodRequests.Add(bloodRequest);

            // Donor 1: Exact match (A+)
            var exactDonor = new Donor
            {
                Id = 10,
                Name = "Alice Exact",
                Email = "alice@example.com",
                Phone = "1112223333",
                BloodType = "A+",
                City = "Springfield",
                State = "IL",
                IsVerified = true,
                IsAvailable = true,
                LastDonationDate = null,
                Latitude = 39.79,
                Longitude = -89.64
            };

            // Donor 2: Compatible match (O+)
            var compatibleDonor = new Donor
            {
                Id = 20,
                Name = "Bob Compatible",
                Email = "bob@example.com",
                Phone = "4445556666",
                BloodType = "O+",
                City = "Springfield",
                State = "IL",
                IsVerified = true,
                IsAvailable = true,
                LastDonationDate = null,
                Latitude = 39.79,
                Longitude = -89.64
            };

            context.Donors.AddRange(exactDonor, compatibleDonor);
            await context.SaveChangesAsync();

            var service = new DonorRecommendationService(context, mockHub.Object, mockMaps.Object);

            // Act
            var results = await service.GetRecommendationsAsync(bloodRequest.Id);

            // Assert
            Assert.Equal(2, results.Count);

            var exactResult = results.FirstOrDefault(r => r.Donor.Id == exactDonor.Id);
            var compatibleResult = results.FirstOrDefault(r => r.Donor.Id == compatibleDonor.Id);

            Assert.NotNull(exactResult);
            Assert.NotNull(compatibleResult);
            Assert.True(exactResult.Score > compatibleResult.Score, 
                $"Expected exact match score ({exactResult.Score}) to be strictly greater than compatible match score ({compatibleResult.Score})");
            Assert.Contains(exactResult.Reasons, r => r.Contains("Exact blood type match") && r.Contains("+30 pts"));
            Assert.Contains(compatibleResult.Reasons, r => r.Contains("Compatible blood type") && r.Contains("+15 pts"));
        }

        [Fact]
        public async Task GetRecommendationsAsync_UnverifiedDonors_AreExcludedFromResults()
        {
            // Arrange
            using var context = CreateInMemoryDbContext();
            var mockHub = new Mock<IHubContext<NotificationHub>>();
            var mockMaps = new Mock<IGoogleMapsService>();

            var bloodRequest = new BloodRequest
            {
                Id = 2,
                PatientName = "Mark Smith",
                BloodType = "B+",
                Units = 1,
                Hospital = "City Clinic",
                City = "Metropolis",
                UrgencyLevel = UrgencyLevel.Normal,
                Status = RequestStatus.Open,
                CreatedAt = DateTime.UtcNow,
                RequiredDate = DateTime.UtcNow.AddDays(3)
            };
            context.BloodRequests.Add(bloodRequest);

            var verifiedDonor = new Donor
            {
                Id = 101,
                Name = "Verified Donor",
                Email = "verified@example.com",
                Phone = "1234567890",
                BloodType = "B+",
                City = "Metropolis",
                State = "NY",
                IsVerified = true,
                IsAvailable = true
            };

            var unverifiedDonor = new Donor
            {
                Id = 102,
                Name = "Unverified Donor",
                Email = "unverified@example.com",
                Phone = "0987654321",
                BloodType = "B+",
                City = "Metropolis",
                State = "NY",
                IsVerified = false,
                IsAvailable = true
            };

            context.Donors.AddRange(verifiedDonor, unverifiedDonor);
            await context.SaveChangesAsync();

            var service = new DonorRecommendationService(context, mockHub.Object, mockMaps.Object);

            // Act
            var results = await service.GetRecommendationsAsync(bloodRequest.Id);

            // Assert
            Assert.Contains(results, r => r.Donor.Id == verifiedDonor.Id);
            Assert.DoesNotContain(results, r => r.Donor.Id == unverifiedDonor.Id);
        }

        [Fact]
        public async Task GetRecommendationsAsync_DonorsInside56DayGap_AreMarkedNotEligible()
        {
            // Arrange
            using var context = CreateInMemoryDbContext();
            var mockHub = new Mock<IHubContext<NotificationHub>>();
            var mockMaps = new Mock<IGoogleMapsService>();

            var bloodRequest = new BloodRequest
            {
                Id = 3,
                PatientName = "Sarah Connor",
                BloodType = "O-",
                Units = 1,
                Hospital = "General Hospital",
                City = "Gotham",
                UrgencyLevel = UrgencyLevel.Critical,
                Status = RequestStatus.Open,
                CreatedAt = DateTime.UtcNow,
                RequiredDate = DateTime.UtcNow.AddDays(1)
            };
            context.BloodRequests.Add(bloodRequest);

            // Donated 20 days ago (strictly within the 56-day waiting period)
            var recentDonor = new Donor
            {
                Id = 201,
                Name = "Recent Donor",
                Email = "recent@example.com",
                Phone = "5551234567",
                BloodType = "O-",
                City = "Gotham",
                State = "NJ",
                IsVerified = true,
                IsAvailable = true,
                LastDonationDate = DateTime.Today.AddDays(-20)
            };

            // Donated 70 days ago (outside the 56-day waiting period)
            var eligibleDonor = new Donor
            {
                Id = 202,
                Name = "Eligible Donor",
                Email = "eligible@example.com",
                Phone = "5557654321",
                BloodType = "O-",
                City = "Gotham",
                State = "NJ",
                IsVerified = true,
                IsAvailable = true,
                LastDonationDate = DateTime.Today.AddDays(-70)
            };

            context.Donors.AddRange(recentDonor, eligibleDonor);
            await context.SaveChangesAsync();

            var service = new DonorRecommendationService(context, mockHub.Object, mockMaps.Object);

            // Act
            var results = await service.GetRecommendationsAsync(bloodRequest.Id);

            // Assert
            var recentResult = results.FirstOrDefault(r => r.Donor.Id == recentDonor.Id);
            var eligibleResult = results.FirstOrDefault(r => r.Donor.Id == eligibleDonor.Id);

            Assert.NotNull(recentResult);
            Assert.False(recentResult.IsEligible, "Donor who donated 20 days ago must not be eligible.");
            Assert.Equal(0, recentResult.Score);
            Assert.Contains(recentResult.Reasons, r => r.Contains("Ineligible - must wait 56 days"));

            Assert.NotNull(eligibleResult);
            Assert.True(eligibleResult.IsEligible, "Donor who donated 70 days ago must be eligible.");
            Assert.True(eligibleResult.Score > 0);
        }
    }
}
