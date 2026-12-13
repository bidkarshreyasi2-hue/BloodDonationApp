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
    public class ScreeningTests
    {
        private static ApplicationDbContext NewDb() => new(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static BloodUnitsController NewController(ApplicationDbContext db) =>
            new(db, new Mock<IBloodInventoryService>().Object, new Mock<IBloodRequestService>().Object)
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
            };

        private static BloodUnit QuarantineBag(string group = "O+") => new()
        {
            BloodType = group, CollectedOn = DateTime.Today, ExpiresOn = DateTime.Today.AddDays(35),
            Status = UnitStatus.Quarantine
        };

        // ---- donor screening ----

        [Fact]
        public void DonorScreening_ValuesInRange_NoErrors()
            => Assert.Empty(DonorScreening.Check(13.5, 60, 120, 80));

        [Theory]
        [InlineData(12.4, 60.0, 120, 80, "Hemoglobin")]
        [InlineData(13.5, 44.9, 120, 80, "WeightKg")]
        [InlineData(13.5, 60.0, 99, 80, "SystolicBp")]
        [InlineData(13.5, 60.0, 181, 80, "SystolicBp")]
        [InlineData(13.5, 60.0, 120, 49, "DiastolicBp")]
        [InlineData(13.5, 60.0, 120, 101, "DiastolicBp")]
        public void DonorScreening_OutOfRange_ReportsThatField(double hb, double wt, int sys, int dia, string field)
            => Assert.Contains(DonorScreening.Check(hb, wt, sys, dia), e => e.Field == field);

        [Fact]
        public void DonorScreening_MissingValues_ReportsAllFour()
            => Assert.Equal(4, DonorScreening.Check(null, null, null, null).Count);

        // ---- TTI rules ----

        [Fact]
        public void TtiRules_AllNegative_Available()
        {
            var pos = TtiRules.PositiveTests(false, false, false, false, false);
            Assert.Empty(pos);
            Assert.Equal(UnitStatus.Available, TtiRules.Decide(pos));
        }

        [Fact]
        public void TtiRules_AnyPositive_DiscardedAndNamesTest()
        {
            var pos = TtiRules.PositiveTests(false, true, false, false, true);
            Assert.Equal(new[] { "HBsAg", "Malaria" }, pos);
            Assert.Equal(UnitStatus.Discarded, TtiRules.Decide(pos));
            Assert.Contains("HBsAg", TtiRules.Reason(pos));
        }

        [Fact]
        public async Task Screen_AllNegative_ReleasesBagAndStoresResult()
        {
            using var db = NewDb();
            db.BloodInventory.Add(new BloodInventory { BloodType = "O+" });
            var bag = QuarantineBag();
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();

            await NewController(db).Screen(bag.Id, false, false, false, false, false);

            Assert.Equal(UnitStatus.Available, bag.Status);
            Assert.Equal(1, db.BloodInventory.Single().UnitsAvailable);
            Assert.Single(db.TtiResults.ToList());
            Assert.Equal("Available", Assert.Single(db.StockLedger.ToList()).ToStatus);
        }

        [Fact]
        public async Task Screen_OnePositive_DiscardsBagAndLogsTest()
        {
            using var db = NewDb();
            db.BloodInventory.Add(new BloodInventory { BloodType = "O+" });
            var bag = QuarantineBag();
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();

            await NewController(db).Screen(bag.Id, true, false, false, false, false);

            Assert.Equal(UnitStatus.Discarded, bag.Status);
            Assert.Equal(0, db.BloodInventory.Single().UnitsAvailable);
            Assert.True(db.TtiResults.Single().Hiv);
            var row = Assert.Single(db.StockLedger.ToList());
            Assert.Equal("Discarded", row.ToStatus);
            Assert.Contains("HIV", row.Reason);
        }

        [Fact]
        public async Task Screen_BagNotInQuarantine_DoesNothing()
        {
            using var db = NewDb();
            var bag = QuarantineBag();
            bag.Status = UnitStatus.Available;
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();

            await NewController(db).Screen(bag.Id, true, false, false, false, false);

            Assert.Equal(UnitStatus.Available, bag.Status);
            Assert.Empty(db.TtiResults.ToList());
            Assert.Empty(db.StockLedger.ToList());
        }

        [Fact]
        public async Task Change_QuarantineBag_CannotBypassTtiForm()
        {
            using var db = NewDb();
            var bag = QuarantineBag();
            db.BloodUnits.Add(bag);
            await db.SaveChangesAsync();

            await NewController(db).Change(bag.Id, UnitStatus.Available, null);

            Assert.Equal(UnitStatus.Quarantine, bag.Status);
            Assert.Empty(db.StockLedger.ToList());
        }

        // ---- first-expiring-first-out ----

        [Fact]
        public void FirstExpiringFirstOut_PicksEarliestExpiryPerGroup()
        {
            var bags = new[]
            {
                new BloodUnit { Id = 1, BloodType = "O+", Status = UnitStatus.Available, ExpiresOn = DateTime.Today.AddDays(20) },
                new BloodUnit { Id = 2, BloodType = "O+", Status = UnitStatus.Available, ExpiresOn = DateTime.Today.AddDays(5) },
                new BloodUnit { Id = 3, BloodType = "O+", Status = UnitStatus.Quarantine, ExpiresOn = DateTime.Today.AddDays(1) },
                new BloodUnit { Id = 4, BloodType = "A-", Status = UnitStatus.Available, ExpiresOn = DateTime.Today.AddDays(9) },
            };

            var result = BloodUnitRules.FirstExpiringFirstOut(bags);

            Assert.Equal(2, result["O+"]);
            Assert.Equal(4, result["A-"]);
            Assert.Equal(2, result.Count);
        }
    }
}
