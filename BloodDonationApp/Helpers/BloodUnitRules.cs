using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BloodDonationApp.Data;
using BloodDonationApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BloodDonationApp.Helpers
{
    /// <summary>Rules for a blood bag's life cycle. Kept out of the controller so they can be unit tested.</summary>
    public static class BloodUnitRules
    {
        /// <summary>True if a person may move a bag from one status to another by hand.</summary>
        public static bool IsAllowed(UnitStatus from, UnitStatus to) => (from, to) is
            (UnitStatus.Quarantine, UnitStatus.Available) or (UnitStatus.Quarantine, UnitStatus.Discarded) or
            (UnitStatus.Available, UnitStatus.Reserved) or (UnitStatus.Reserved, UnitStatus.Available) or
            (UnitStatus.Reserved, UnitStatus.Issued);

        /// <summary>For each blood group, the id of the Available bag that expires first (use it first).</summary>
        public static Dictionary<string, int> FirstExpiringFirstOut(IEnumerable<BloodUnit> bags) =>
            bags.Where(b => b.Status == UnitStatus.Available)
                .GroupBy(b => b.BloodType)
                .ToDictionary(g => g.Key, g => g.OrderBy(b => b.ExpiresOn).ThenBy(b => b.Id).First().Id);

        /// <summary>Moves every bag past its expiry date to Expired (one ledger row each) and saves. Returns how many.</summary>
        public static async Task<int> ExpireOldAsync(ApplicationDbContext db, string reason = "Passed 35-day expiry date")
        {
            var old = await db.BloodUnits.Where(u => u.ExpiresOn <= DateTime.Today &&
                (u.Status == UnitStatus.Quarantine || u.Status == UnitStatus.Available || u.Status == UnitStatus.Reserved)).ToListAsync();
            foreach (var u in old) await MoveAsync(db, u, UnitStatus.Expired, reason);
            if (old.Count > 0) await db.SaveChangesAsync();
            return old.Count;
        }

        /// <summary>Changes the status, writes one ledger row and keeps the Available/Reserved counters right. Caller saves.</summary>
        public static async Task MoveAsync(ApplicationDbContext db, BloodUnit u, UnitStatus to, string reason)
        {
            db.StockLedger.Add(new StockLedgerEntry
            {
                BloodUnitId = u.Id, BloodType = u.BloodType, FromStatus = u.Status.ToString(), ToStatus = to.ToString(),
                RequestId = u.RequestId,
                Reason = reason, Timestamp = DateTime.Now
            });
            var stock = await db.BloodInventory.FirstOrDefaultAsync(i => i.BloodType == u.BloodType);
            if (stock != null)
            {
                if (u.Status == UnitStatus.Available) stock.UnitsAvailable = Math.Max(0, stock.UnitsAvailable - 1);
                if (u.Status == UnitStatus.Reserved) stock.UnitsReserved = Math.Max(0, stock.UnitsReserved - 1);
                if (to == UnitStatus.Available) stock.UnitsAvailable++;
                if (to == UnitStatus.Reserved) stock.UnitsReserved++;
                stock.LastUpdated = DateTime.Now;
            }
            u.Status = to;
            if (to == UnitStatus.Available || to == UnitStatus.Expired) u.RequestId = null;
        }
    }
}
