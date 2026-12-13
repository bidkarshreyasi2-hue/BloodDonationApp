using System;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using BloodDonationApp.Application.DTOs;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Application.Services;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Data;
using BloodDonationApp.Hubs;
using BloodDonationApp.Infrastructure.Repositories;
using BloodDonationApp.Models;
using BloodDonationApp.Services;

namespace BloodDonationApp.Tests
{
    public class RequestStateMachineTests
    {
        private BloodRequestService CreateService(ApplicationDbContext context)
        {
            var bloodRequestRepo = new BloodRequestRepository(context);
            var mockDonorRepo = new Mock<IDonorRepository>();
            var mockMaps = new Mock<IGoogleMapsService>();
            var mockRecommendation = new Mock<IDonorRecommendationService>();
            var mockAuditRepo = new Mock<IRepository<AuditLog>>();
            var mockHub = new Mock<IHubContext<NotificationHub>>();
            var mockMapper = new Mock<IMapper>();
            var mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
            var mockQueue = new Mock<INotificationQueue>();

            return new BloodRequestService(
                bloodRequestRepo,
                mockDonorRepo.Object,
                mockMaps.Object,
                mockRecommendation.Object,
                mockAuditRepo.Object,
                mockHub.Object,
                mockMapper.Object,
                mockHttpContextAccessor.Object,
                mockQueue.Object
            );
        }

        [Theory]
        [InlineData(RequestStatus.Open, RequestStatus.Matched)]
        [InlineData(RequestStatus.Open, RequestStatus.Cancelled)]
        [InlineData(RequestStatus.Matched, RequestStatus.Fulfilled)]
        [InlineData(RequestStatus.Matched, RequestStatus.Cancelled)]
        public void ValidateStatusTransition_AllowedTransitions_DoesNotThrow(RequestStatus currentStatus, RequestStatus newStatus)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var context = new ApplicationDbContext(options);
            var service = CreateService(context);

            var exception = Record.Exception(() => service.ValidateStatusTransition(currentStatus, newStatus));

            Assert.Null(exception);
        }

        [Theory]
        [InlineData(RequestStatus.Open, RequestStatus.Open)]
        [InlineData(RequestStatus.Open, RequestStatus.Fulfilled)]
        [InlineData(RequestStatus.Matched, RequestStatus.Open)]
        [InlineData(RequestStatus.Matched, RequestStatus.Matched)]
        [InlineData(RequestStatus.Fulfilled, RequestStatus.Open)]
        [InlineData(RequestStatus.Fulfilled, RequestStatus.Matched)]
        [InlineData(RequestStatus.Fulfilled, RequestStatus.Fulfilled)]
        [InlineData(RequestStatus.Fulfilled, RequestStatus.Cancelled)]
        [InlineData(RequestStatus.Cancelled, RequestStatus.Open)]
        [InlineData(RequestStatus.Cancelled, RequestStatus.Matched)]
        [InlineData(RequestStatus.Cancelled, RequestStatus.Fulfilled)]
        [InlineData(RequestStatus.Cancelled, RequestStatus.Cancelled)]
        public void ValidateStatusTransition_DisallowedTransitions_ThrowsInvalidOperationException(RequestStatus currentStatus, RequestStatus newStatus)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var context = new ApplicationDbContext(options);
            var service = CreateService(context);

            var ex = Assert.Throws<InvalidOperationException>(() => service.ValidateStatusTransition(currentStatus, newStatus));
            Assert.Contains($"Invalid status transition from {currentStatus} to {newStatus}", ex.Message);
        }

        [Fact]
        public async Task UpdateStatusAsync_ValidTransition_UpdatesEntityStatus()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var context = new ApplicationDbContext(options);

            var request = new BloodRequest
            {
                Id = 1,
                PatientName = "Patient A",
                BloodType = "O+",
                Units = 2,
                Hospital = "General Hospital",
                City = "Springfield",
                Status = RequestStatus.Open
            };
            context.BloodRequests.Add(request);
            await context.SaveChangesAsync();

            var service = CreateService(context);

            var success = await service.UpdateStatusAsync(request.Id, RequestStatus.Matched, "Matched with Alice");

            Assert.True(success);
            var updated = await context.BloodRequests.FindAsync(request.Id);
            Assert.NotNull(updated);
            Assert.Equal(RequestStatus.Matched, updated.Status);
        }

        [Fact]
        public async Task UpdateStatusAsync_DisallowedTransition_ThrowsAndDoesNotUpdateStatus()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var context = new ApplicationDbContext(options);

            var request = new BloodRequest
            {
                Id = 2,
                PatientName = "Patient B",
                BloodType = "B+",
                Units = 1,
                Hospital = "City Hospital",
                City = "Springfield",
                Status = RequestStatus.Fulfilled
            };
            context.BloodRequests.Add(request);
            await context.SaveChangesAsync();

            var service = CreateService(context);

            await Assert.ThrowsAsync<InvalidOperationException>(() => 
                service.UpdateStatusAsync(request.Id, RequestStatus.Open));

            var entity = await context.BloodRequests.FindAsync(request.Id);
            Assert.NotNull(entity);
            Assert.Equal(RequestStatus.Fulfilled, entity.Status);
        }
    }
}
