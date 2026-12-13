using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using AutoMapper;
using BloodDonationApp.Application.DTOs;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Filters;
using BloodDonationApp.Helpers;
using BloodDonationApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BloodDonationApp.Controllers
{
    [AuthFilter(RequiredRole = "BloodBank")]
    public class BloodBankController : Controller
    {
        private readonly IBloodInventoryService _bloodInventoryService;
        private readonly IBloodInventoryRepository _bloodInventoryRepository;
        private readonly IRepository<DonationRecord> _donationRecordRepository;
        private readonly IDonorRepository _donorRepository;
        private readonly IBloodRequestRepository _bloodRequestRepository;
        private readonly IBloodRequestService _bloodRequestService;
        private readonly IMapper _mapper;

        public BloodBankController(
            IBloodInventoryService bloodInventoryService,
            IBloodInventoryRepository bloodInventoryRepository,
            IRepository<DonationRecord> donationRecordRepository,
            IDonorRepository donorRepository,
            IBloodRequestRepository bloodRequestRepository,
            IBloodRequestService bloodRequestService,
            IMapper mapper)
        {
            _bloodInventoryService = bloodInventoryService;
            _bloodInventoryRepository = bloodInventoryRepository;
            _donationRecordRepository = donationRecordRepository;
            _donorRepository = donorRepository;
            _bloodRequestRepository = bloodRequestRepository;
            _bloodRequestService = bloodRequestService;
            _mapper = mapper;
        }

        // GET: BloodBank/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var inventoryDtos = await _bloodInventoryService.GetAllInventoryAsync();
            var inventory = _mapper.Map<List<BloodInventory>>(inventoryDtos);

            var donations = (await _donationRecordRepository.GetAllAsync()).ToList();

            ViewBag.TotalInventoryUnits = inventory.Sum(i => i.UnitsAvailable);
            ViewBag.LowStockCount = inventory.Count(i => i.UnitsAvailable < 5);
            ViewBag.PendingDonationsCount = donations.Count(d => d.Status == "Pending");
            ViewBag.CompletedDonationsCount = donations.Count(d => d.Status == "Completed");

            var recentDonations = donations
                .OrderByDescending(d => d.DonationDate)
                .Take(5)
                .ToList();

            ViewBag.Inventory = inventory;

            // Bags that expire within the next 7 days
            var db = HttpContext.RequestServices.GetRequiredService<BloodDonationApp.Data.ApplicationDbContext>();
            var limit = DateTime.Today.AddDays(7);
            ViewBag.ExpiringSoon = await db.BloodUnits
                .Where(u => u.ExpiresOn > DateTime.Today && u.ExpiresOn <= limit &&
                    (u.Status == UnitStatus.Quarantine || u.Status == UnitStatus.Available || u.Status == UnitStatus.Reserved))
                .OrderBy(u => u.ExpiresOn).ToListAsync();
            return View(recentDonations);
        }

        // GET: BloodBank/Inventory
        public async Task<IActionResult> Inventory()
        {
            var inventoryDtos = await _bloodInventoryService.GetAllInventoryAsync();
            var inventory = _mapper.Map<List<BloodInventory>>(inventoryDtos);
            return View(inventory);
        }

        // POST: BloodBank/UpdateStock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStock(int id, int units)
        {
            // Manual stock edits are disabled: stock changes only through bag status changes, which are logged.
            TempData["ErrorMessage"] = "Stock cannot be edited by hand. Use Blood Bags (TTI, reserve, issue); every change is recorded in the Stock Ledger.";
            return RedirectToAction(nameof(Inventory));
        }

        // GET: BloodBank/Donations
        public async Task<IActionResult> Donations(string? status)
        {
            var donations = (await _donationRecordRepository.GetAllAsync()).ToList();

            if (!string.IsNullOrEmpty(status))
            {
                donations = donations.Where(d => string.Equals(d.Status, status, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.SelectedStatus = status;

            // Load donor details for records
            var donors = (await _donorRepository.GetAllAsync()).ToDictionary(d => d.Id);
            foreach (var d in donations)
            {
                if (donors.TryGetValue(d.DonorId, out var donor))
                {
                    d.Donor = donor;
                }
            }

            return View(donations.OrderByDescending(d => d.DonationDate).ToList());
        }

        // POST: BloodBank/ConfirmDonation
        // BloodBank users can update inventory and confirm a donation, which updates the DonationRecord and BloodInventory.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmDonation(int id)
        {
            var donation = await _donationRecordRepository.GetByIdAsync(id);
            if (donation == null)
            {
                TempData["ErrorMessage"] = "Donation record not found.";
                return RedirectToAction(nameof(Donations));
            }

            if (donation.Status == "Completed")
            {
                TempData["ErrorMessage"] = $"Donation #{id} has already been confirmed.";
                return RedirectToAction(nameof(Donations));
            }

            // 1. Update DonationRecord status
            donation.Status = "Completed";
            _donationRecordRepository.Update(donation);
            await _donationRecordRepository.SaveChangesAsync();

            // 2. One bag per unit, held in quarantine until TTI screening
            var db = HttpContext.RequestServices.GetRequiredService<BloodDonationApp.Data.ApplicationDbContext>();
            var newBags = new System.Collections.Generic.List<BloodUnit>();
            for (var n = 0; n < donation.Units; n++)
            {
                var bag = new BloodUnit
                {
                    DonationRecordId = donation.Id,
                    BloodType = donation.BloodType.Trim().ToUpper().Replace(" ", "+"),
                    CollectedOn = donation.DonationDate.Date,
                    ExpiresOn = donation.DonationDate.Date.AddDays(35)
                };
                newBags.Add(bag);
                db.BloodUnits.Add(bag);
            }
            await db.SaveChangesAsync();
            foreach (var bag in newBags)
                db.StockLedger.Add(new StockLedgerEntry
                {
                    BloodUnitId = bag.Id, BloodType = bag.BloodType, FromStatus = "-", ToStatus = "Quarantine",
                    Reason = $"Donation #{donation.Id} recorded; awaiting TTI screening", Timestamp = DateTime.Now
                });
            await db.SaveChangesAsync();

            // 3. Update Donor stats
            var donor = await _donorRepository.GetByIdAsync(donation.DonorId);
            if (donor != null)
            {
                donor.LastDonationDate = DateTime.Today;
                donor.TotalDonations += 1;
                donor.RewardPoints += donation.Units * 50;
                donor.LifetimePoints += donation.Units * 50;
                _donorRepository.Update(donor);
                await _donorRepository.SaveChangesAsync();
            }

            // 4. If there's an active Matched blood request for this donor/hospital, mark it fulfilled
            var matchedRequests = await _bloodRequestRepository.GetBloodRequestsWithFulfilledDonorAsync();
            var matchedReq = matchedRequests.FirstOrDefault(r => 
                r.FulfilledBy == donation.DonorId && 
                r.Status == RequestStatus.Matched);

            if (matchedReq != null)
            {
                try
                {
                    await _bloodRequestService.UpdateStatusAsync(matchedReq.Id, RequestStatus.Fulfilled, $"Donation #{donation.Id} confirmed by blood bank");
                }
                catch (Exception ex)
                {
                    Serilog.Log.Warning(ex, "Could not auto-fulfill request #{RequestId}", matchedReq.Id);
                }
            }

            // 5. Write audit log
            AuditService.LogAction(
                null,
                HttpContext,
                "ConfirmDonation",
                "DonationRecord",
                donation.Id,
                $"Confirmed donation #{donation.Id} of {donation.Units} unit(s) of {donation.BloodType} by Donor #{donation.DonorId}. Blood inventory updated."
            );

            TempData["SuccessMessage"] = $"Donation #{donation.Id} has been confirmed! {donation.Units} {donation.BloodType} bag(s) in quarantine; stock updates after TTI screening.";
            return RedirectToAction(nameof(Donations));
        }

        // GET: BloodBank/RecordDonation
        [HttpGet]
        public async Task<IActionResult> RecordDonation()
        {
            var donors = (await _donorRepository.GetAllAsync()).OrderBy(d => d.Name).ToList();
            ViewBag.Donors = donors;

            var model = new DonationRecord
            {
                DonationDate = DateTime.Today,
                Units = 1,
                Hospital = HttpContext.Session.GetString("BloodBankName") ?? "Blood Bank Center",
                City = "Local Center",
                Status = "Pending"
            };

            return View(model);
        }

        // POST: BloodBank/RecordDonation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordDonation(DonationRecord model, bool autoConfirm = true)
        {
            ModelState.Remove(nameof(DonationRecord.Donor)); // not posted by the form
            ModelState.Remove(nameof(DonationRecord.BloodType)); // set from the donor below
            var donor = await _donorRepository.GetByIdAsync(model.DonorId);
            if (donor == null)
            {
                ModelState.AddModelError("DonorId", "Please select a valid donor.");
            }
            else
            {
                model.BloodType = donor.BloodType;
                if (donor.Age < 18 || donor.Age > 65)
                    ModelState.AddModelError("DonorId", "Donor age must be 18 to 65.");
                if (donor.LastDonationDate is { } last && model.DonationDate.Date < last.Date.AddDays(56))
                    ModelState.AddModelError("DonorId", $"Not eligible until {last.AddDays(56):dd MMM yyyy}.");
            }

            foreach (var (field, message) in DonorScreening.Check(model.Hemoglobin, model.WeightKg, model.SystolicBp, model.DiastolicBp))
                ModelState.AddModelError(field, message);

            if (ModelState.IsValid)
            {
                model.Status = "Pending";
                await _donationRecordRepository.AddAsync(model);
                await _donationRecordRepository.SaveChangesAsync();

                if (autoConfirm)
                {
                    return await ConfirmDonation(model.Id);
                }

                TempData["SuccessMessage"] = $"Donation record #{model.Id} created successfully.";
                return RedirectToAction(nameof(Donations));
            }

            var donors = (await _donorRepository.GetAllAsync()).OrderBy(d => d.Name).ToList();
            ViewBag.Donors = donors;
            return View(model);
        }
    }
}
