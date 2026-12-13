using System;
using System.Linq;
using System.Threading.Tasks;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Data;
using BloodDonationApp.Filters;
using BloodDonationApp.Helpers;
using BloodDonationApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BloodDonationApp.Controllers
{
    [AuthFilter(RequiredRole = "BloodBank")]
    public class BloodUnitsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IBloodInventoryService _inventory;
        private readonly IBloodRequestService _requests;

        public BloodUnitsController(ApplicationDbContext db, IBloodInventoryService inventory, IBloodRequestService requests)
        {
            _db = db;
            _inventory = inventory;
            _requests = requests;
        }

        public async Task<IActionResult> Index()
        {
            if (await BloodUnitRules.ExpireOldAsync(_db) > 0) _inventory.ClearInventoryCache();
            ViewBag.Tti = (await _db.TtiResults.ToListAsync()).GroupBy(t => t.BloodUnitId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.Id).First());
            ViewBag.Requests = await _db.BloodRequests
                .Where(r => r.Status == RequestStatus.Open || r.Status == RequestStatus.Matched)
                .OrderByDescending(r => r.UrgencyLevel).ToListAsync();
            return View(await _db.BloodUnits.OrderBy(u => u.ExpiresOn).ToListAsync());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Change(int id, UnitStatus to, int? requestId)
        {
            var u = await _db.BloodUnits.FindAsync(id);
            if (u != null && u.Status == UnitStatus.Quarantine)
            {
                TempData["ErrorMessage"] = "Record the five TTI test results to release or discard a quarantined bag.";
                return RedirectToAction(nameof(Index));
            }
            var allowed = u != null && u.ExpiresOn > DateTime.Today && BloodUnitRules.IsAllowed(u.Status, to);
            if (!allowed) return RedirectToAction(nameof(Index));

            var reqId = to == UnitStatus.Reserved ? requestId : u!.RequestId;
            var req = reqId == null ? null : await _db.BloodRequests.FindAsync(reqId.Value);
            var active = req != null && (req.Status == RequestStatus.Open || req.Status == RequestStatus.Matched);

            if (to == UnitStatus.Reserved)
            {
                var held = await _db.BloodUnits.CountAsync(x => x.RequestId == requestId &&
                    (x.Status == UnitStatus.Reserved || x.Status == UnitStatus.Issued));
                if (!active || req!.BloodType != u!.BloodType || held >= req.Units)
                {
                    TempData["ErrorMessage"] = "Select an open request of the same blood group that still needs units.";
                    return RedirectToAction(nameof(Index));
                }
                u.RequestId = requestId;
            }
            if (to == UnitStatus.Issued && u!.RequestId != null && !active)
            {
                TempData["ErrorMessage"] = "That request is closed. Release the bag.";
                return RedirectToAction(nameof(Index));
            }

            await Move(u!, to, ReasonFor(to, reqId));
            await Save();

            if (to == UnitStatus.Issued && req != null &&
                await _db.BloodUnits.CountAsync(x => x.RequestId == req.Id && x.Status == UnitStatus.Issued) >= req.Units)
            {
                if (req.Status == RequestStatus.Open) await _requests.UpdateStatusAsync(req.Id, RequestStatus.Matched, "Bags issued");
                await _requests.UpdateStatusAsync(req.Id, RequestStatus.Fulfilled, "Bags issued by blood bank");
                TempData["SuccessMessage"] = $"Request #{req.Id} is now Fulfilled.";
            }
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Records the result of each TTI test; any positive test discards the bag, otherwise it becomes Available.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Screen(int id, bool hiv, bool hbsag, bool hcv, bool syphilis, bool malaria)
        {
            var u = await _db.BloodUnits.FindAsync(id);
            if (u == null || u.Status != UnitStatus.Quarantine || u.ExpiresOn <= DateTime.Today)
            {
                TempData["ErrorMessage"] = "Only an unexpired bag in Quarantine can be screened.";
                return RedirectToAction(nameof(Index));
            }
            var positives = TtiRules.PositiveTests(hiv, hbsag, hcv, syphilis, malaria);
            var to = TtiRules.Decide(positives);
            _db.TtiResults.Add(new TtiResult
            {
                BloodUnitId = u.Id, Hiv = hiv, Hbsag = hbsag, Hcv = hcv, Syphilis = syphilis, Malaria = malaria,
                TestedOn = DateTime.Now
            });
            await Move(u, to, TtiRules.Reason(positives));
            await Save();
            TempData["SuccessMessage"] = to == UnitStatus.Available
                ? $"Bag #{u.Id}: all tests negative. Released to stock."
                : $"Bag #{u.Id}: positive for {string.Join(", ", positives)}. Bag discarded.";
            return RedirectToAction(nameof(Index));
        }

        private static string ReasonFor(UnitStatus to, int? reqId) => to switch
        {
            UnitStatus.Available => "TTI negative / released back to stock",
            UnitStatus.Discarded => "TTI positive: discarded",
            UnitStatus.Reserved => $"Reserved for request #{reqId}",
            UnitStatus.Issued => $"Issued for request #{reqId}",
            _ => to.ToString()
        };

        public async Task<IActionResult> Ledger()
        {
            var rows = await _db.StockLedger.OrderByDescending(l => l.Timestamp).ThenByDescending(l => l.Id).Take(300).ToListAsync();
            return View(rows);
        }

        private Task Move(BloodUnit u, UnitStatus to, string reason) => BloodUnitRules.MoveAsync(_db, u, to, reason);

        private async Task Save()
        {
            await _db.SaveChangesAsync();
            _inventory.ClearInventoryCache();
        }
    }
}
