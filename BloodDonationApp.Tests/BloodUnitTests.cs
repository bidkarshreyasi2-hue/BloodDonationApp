using System;
using System.Linq;
using System.Threading.Tasks;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Controllers;
using BloodDonationApp.Data;
using BloodDonationApp.Helpers;
using BloodDonationApp.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BloodDonationApp.Tests
{
    public class BloodUnitTests
    {
        private static ApplicationDbContext NewDb() => new(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        // ---- 1. Allowed / rejected transitions ----

        [Theory]
        [InlineData(UnitStatus.Quarantine, UnitStatus.Available)]
        [InlineData(UnitStatus.Quarantine, UnitStatus.Discarded)]
        [InlineData(UnitStatus.Available, UnitStatus.Reserved)]
        [InlineData(UnitStatus.Reserved, UnitStatus.Available)]
        [InlineData(UnitStatus.Reserved, UnitStatus.Issued)]
        public void IsAllowed_ValidTransitions_ReturnsTrue(UnitStatus from, UnitStatus to)
            => Assert.True(BloodUnitRules.IsAllowed(from, to));

        [Theory]
        [InlineData(UnitStatus.Quarantine, UnitStatus.Issued)]   // cannot skip TTI
        [InlineData(UnitStatus.Quarantine, UnitStatus.Reserved)]
        [InlineData(UnitStatus.Available, UnitStatus.Issued)]    // must be reserved first
        [InlineData(UnitStatus.Issued, UnitStatus.Available)]    // issued bag never returns
        [InlineData(UnitStatus.Discarded, UnitStatus.Available)]
        [InlineData(UnitStatus.Expired, UnitStatus.Available)]
        public void IsAllowed_InvalidTransitions_ReturnsFalse(UnitStatus from, UnitStatus to)
            => Assert.False(BloodUnitRules.IsAllowed(from, to));

        // ---- 2. Ledger row + counters ----

        [Fact]
        public async Task MoveAsync_WritesOneLedgerRowAndChangesStatus()
        {
            using var db = NewDb();
            var bag = new BloodUnit { BloodType = "O+", CollectedOn = DateTime.Today, ExpiresOn = DateTime.Today.AddDays(35) };
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();

            await BloodUnitRules.MoveAsync(db, bag, UnitStatus.Available, "TTI negative");
            await db.SaveChangesAsync();

            var row = Assert.Single(db.StockLedger.ToList());
            Assert.Equal(bag.Id, row.BloodUnitId);
            Assert.Equal("Quarantine", row.FromStatus);
            Assert.Equal("Available", row.ToStatus);
            Assert.Equal(UnitStatus.Available, bag.Status);
        }

        [Fact]
        public async Task MoveAsync_UpdatesAvailableAndReservedCounters()
        {
            using var db = NewDb();
            db.BloodInventory.Add(new BloodInventory { BloodType = "O+", UnitsAvailable = 0, UnitsReserved = 0 });
            var bag = new BloodUnit { BloodType = "O+", CollectedOn = DateTime.Today, ExpiresOn = DateTime.Today.AddDays(35) };
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();

            await BloodUnitRules.MoveAsync(db, bag, UnitStatus.Available, "TTI negative");
            await db.SaveChangesAsync();
            var stock = db.BloodInventory.Single();
            Assert.Equal(1, stock.UnitsAvailable);

            await BloodUnitRules.MoveAsync(db, bag, UnitStatus.Reserved, "Reserved");
            await db.SaveChangesAsync();
            Assert.Equal(0, stock.UnitsAvailable);
            Assert.Equal(1, stock.UnitsReserved);

            await BloodUnitRules.MoveAsync(db, bag, UnitStatus.Issued, "Issued");
            await db.SaveChangesAsync();
            Assert.Equal(0, stock.UnitsReserved);
            Assert.Equal(3, db.StockLedger.Count());
        }

        // ---- 3. Request fulfilment ----

        [Fact]
        public async Task Change_LastBagIssued_MarksRequestFulfilled()
        {
            using var db = NewDb();
            var req = new BloodRequest
            {
                PatientName = "P", BloodType = "O+", Units = 1, Hospital = "H", City = "Pune",
                ContactNumber = "9999999999", RequiredDate = DateTime.Today, RequesterName = "R",
                Status = RequestStatus.Open
            };
            db.BloodRequests.Add(req);
            await db.SaveChangesAsync();
            var bag = new BloodUnit
            {
                BloodType = "O+", CollectedOn = DateTime.Today, ExpiresOn = DateTime.Today.AddDays(30),
                Status = UnitStatus.Reserved, RequestId = req.Id
            };
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();

            var requests = new Mock<IBloodRequestService>();
            requests.Setup(r => r.UpdateStatusAsync(It.IsAny<int>(), It.IsAny<RequestStatus>(), It.IsAny<string?>()))
                    .ReturnsAsync(true);
            var controller = new BloodUnitsController(db, new Mock<IBloodInventoryService>().Object, requests.Object)
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
            };

            await controller.Change(bag.Id, UnitStatus.Issued, null);

            Assert.Equal(UnitStatus.Issued, bag.Status);
            requests.Verify(r => r.UpdateStatusAsync(req.Id, RequestStatus.Fulfilled, It.IsAny<string?>()), Times.Once);
        }

        [Fact]
        public async Task Change_InvalidTransition_DoesNothing()
        {
            using var db = NewDb();
            var bag = new BloodUnit
            {
                BloodType = "O+", CollectedOn = DateTime.Today, ExpiresOn = DateTime.Today.AddDays(30),
                Status = UnitStatus.Quarantine
            };
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();
            var controller = new BloodUnitsController(db, new Mock<IBloodInventoryService>().Object,
                new Mock<IBloodRequestService>().Object)
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
            };

            await controller.Change(bag.Id, UnitStatus.Issued, null);   // Quarantine -> Issued is not allowed

            Assert.Equal(UnitStatus.Quarantine, bag.Status);
            Assert.Empty(db.StockLedger.ToList());
        }
    }
}
