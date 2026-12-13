using System;
using System.Linq;
using System.Threading.Tasks;
using BloodDonationApp.Data;
using BloodDonationApp.Helpers;
using BloodDonationApp.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodDonationApp.Tests
{
    public class ExpiryTests
    {
        private static ApplicationDbContext NewDb() => new(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        private static BloodUnit Bag(UnitStatus status, int daysToExpiry) => new()
        {
            BloodType = "O+", CollectedOn = DateTime.Today.AddDays(daysToExpiry - 35),
            ExpiresOn = DateTime.Today.AddDays(daysToExpiry), Status = status
        };

        [Fact]
        public async Task ExpireOldAsync_ExpiresOnlyOldActiveBags_AndWritesLedger()
        {
            using var db = NewDb();
            db.BloodInventory.Add(new BloodInventory { BloodType = "O+", UnitsAvailable = 1 });
            var oldAvailable = Bag(UnitStatus.Available, -1);
            var fresh = Bag(UnitStatus.Quarantine, 10);
            var oldIssued = Bag(UnitStatus.Issued, -5);   // already issued: must stay Issued
            db.BloodUnits.AddRange(oldAvailable, fresh, oldIssued);
            await db.SaveChangesAsync();

            var count = await BloodUnitRules.ExpireOldAsync(db);

            Assert.Equal(1, count);
            Assert.Equal(UnitStatus.Expired, oldAvailable.Status);
            Assert.Equal(UnitStatus.Quarantine, fresh.Status);
            Assert.Equal(UnitStatus.Issued, oldIssued.Status);
            var row = Assert.Single(db.StockLedger.ToList());
            Assert.Equal("Available", row.FromStatus);
            Assert.Equal("Expired", row.ToStatus);
            Assert.Equal(0, db.BloodInventory.Single().UnitsAvailable);
        }

        [Fact]
        public async Task ExpireOldAsync_RunTwice_DoesNotDuplicateLedgerRows()
        {
            using var db = NewDb();
            db.BloodUnits.Add(Bag(UnitStatus.Quarantine, -2));
            await db.SaveChangesAsync();

            await BloodUnitRules.ExpireOldAsync(db);
            var second = await BloodUnitRules.ExpireOldAsync(db);

            Assert.Equal(0, second);
            Assert.Single(db.StockLedger.ToList());
        }
    }
}
