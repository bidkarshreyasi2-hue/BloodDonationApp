using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using BloodDonationApp.Application.DTOs;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Filters;
using BloodDonationApp.Helpers;
using BloodDonationApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace BloodDonationApp.Controllers
{
    [AuthFilter(RequiredRole = "Hospital")]
    public class HospitalController : Controller
    {
        private readonly IBloodRequestService _bloodRequestService;
        private readonly IRepository<Hospital> _hospitalRepository;
        private readonly IMapper _mapper;

        public HospitalController(
            IBloodRequestService bloodRequestService,
            IRepository<Hospital> hospitalRepository,
            IMapper mapper)
        {
            _bloodRequestService = bloodRequestService;
            _hospitalRepository = hospitalRepository;
            _mapper = mapper;
        }

        private int GetCurrentHospitalId()
        {
            var idStr = HttpContext.Session.GetString("HospitalId") ?? HttpContext.Session.GetString("UserId");
            if (int.TryParse(idStr, out int id))
            {
                return id;
            }
            return 0;
        }

        // GET: Hospital/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            int hospitalId = GetCurrentHospitalId();
            var requestsDto = await _bloodRequestService.GetRequestsByHospitalIdAsync(hospitalId);
            var requests = _mapper.Map<List<BloodRequest>>(requestsDto);

            ViewBag.TotalRequests = requests.Count;
            ViewBag.OpenRequests = requests.Count(r => r.Status == RequestStatus.Open);
            ViewBag.MatchedRequests = requests.Count(r => r.Status == RequestStatus.Matched);
            ViewBag.FulfilledRequests = requests.Count(r => r.Status == RequestStatus.Fulfilled);
            ViewBag.CancelledRequests = requests.Count(r => r.Status == RequestStatus.Cancelled);

            var recentRequests = requests.OrderByDescending(r => r.CreatedAt).Take(5).ToList();
            return View(recentRequests);
        }

        // GET: Hospital/Requests
        public async Task<IActionResult> Requests(string? status)
        {
            int hospitalId = GetCurrentHospitalId();
            var requestsDto = await _bloodRequestService.GetRequestsByHospitalIdAsync(hospitalId);
            var requests = _mapper.Map<List<BloodRequest>>(requestsDto);

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<RequestStatus>(status, true, out var statusEnum))
            {
                requests = requests.Where(r => r.Status == statusEnum).ToList();
            }

            ViewBag.SelectedStatus = status;
            return View(requests.OrderByDescending(r => r.CreatedAt).ToList());
        }

        // GET: Hospital/Create
        [HttpGet]
        public async Task<IActionResult> Create(string? bloodType)
        {
            int hospitalId = GetCurrentHospitalId();
            var hospital = await _hospitalRepository.GetByIdAsync(hospitalId);

            var model = new BloodRequest
            {
                HospitalId = hospitalId,
                Hospital = hospital?.Name ?? HttpContext.Session.GetString("HospitalName") ?? "Hospital",
                City = hospital?.City ?? string.Empty,
                ContactNumber = hospital?.Phone ?? string.Empty,
                RequesterName = hospital?.Name ?? "Hospital Staff",
                RequesterEmail = hospital?.Email ?? string.Empty,
                RequiredDate = DateTime.Today.AddDays(2)
            };

            if (!string.IsNullOrEmpty(bloodType))
            {
                model.BloodType = bloodType.Replace(" ", "+").Trim();
            }

            return View(model);
        }

        // POST: Hospital/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientName,BloodType,Units,Hospital,City,ContactNumber,RequiredDate,UrgencyLevel,RequesterName,RequesterEmail,Diagnosis,IsAnonymous")] BloodRequest bloodRequest)
        {
            int hospitalId = GetCurrentHospitalId();
            bloodRequest.HospitalId = hospitalId;

            if (ModelState.IsValid)
            {
                try
                {
                    var dto = _mapper.Map<BloodRequestDto>(bloodRequest);
                    dto.HospitalId = hospitalId;
                    var created = await _bloodRequestService.CreateRequestAsync(dto);

                    TempData["SuccessMessage"] = $"Blood request #{created.Id} created successfully with status: {created.Status}.";
                    return RedirectToAction(nameof(Confirmation), new { id = created.Id });
                }
                catch (Exception ex)
                {
                    Serilog.Log.Error(ex, "Error creating blood request for hospital {HospitalId}", hospitalId);
                    TempData["ErrorMessage"] = "A database error occurred while creating your blood request.";
                    return View(bloodRequest);
                }
            }

            return View(bloodRequest);
        }

        // GET: Hospital/Confirmation/5 (SRS 5.5 - shows request ID and status)
        [HttpGet]
        public async Task<IActionResult> Confirmation(int id)
        {
            var requestDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (requestDto == null || requestDto.HospitalId != GetCurrentHospitalId())
            {
                return NotFound();
            }

            var request = _mapper.Map<BloodRequest>(requestDto);
            return View(request);
        }

        // GET: Hospital/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var requestDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (requestDto == null || requestDto.HospitalId != GetCurrentHospitalId())
            {
                return NotFound();
            }

            if (requestDto.Status == RequestStatus.Fulfilled || requestDto.Status == RequestStatus.Cancelled)
            {
                TempData["ErrorMessage"] = $"Cannot edit request #{id} because it is already {requestDto.Status}.";
                return RedirectToAction(nameof(Requests));
            }

            var request = _mapper.Map<BloodRequest>(requestDto);
            return View(request);
        }

        // POST: Hospital/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BloodRequest model)
        {
            int hospitalId = GetCurrentHospitalId();
            var existingDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (existingDto == null || existingDto.HospitalId != hospitalId)
            {
                return NotFound();
            }

            if (existingDto.Status == RequestStatus.Fulfilled || existingDto.Status == RequestStatus.Cancelled)
            {
                TempData["ErrorMessage"] = $"Cannot edit request #{id} because it is already {existingDto.Status}.";
                return RedirectToAction(nameof(Requests));
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var dto = _mapper.Map<BloodRequestDto>(model);
                    dto.Id = id;
                    dto.HospitalId = hospitalId;
                    await _bloodRequestService.UpdateRequestAsync(dto);

                    TempData["SuccessMessage"] = $"Blood request #{id} updated successfully.";
                    return RedirectToAction(nameof(Requests));
                }
                catch (Exception ex)
                {
                    Serilog.Log.Error(ex, "Error updating request #{RequestId}", id);
                    TempData["ErrorMessage"] = "A database error occurred while updating the request.";
                    return View(model);
                }
            }

            return View(model);
        }

        // GET: Hospital/Cancel/5 (SRS 5.5 - Asking for confirmation before cancelling)
        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
        {
            var requestDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (requestDto == null || requestDto.HospitalId != GetCurrentHospitalId())
            {
                return NotFound();
            }

            if (requestDto.Status == RequestStatus.Fulfilled || requestDto.Status == RequestStatus.Cancelled)
            {
                TempData["ErrorMessage"] = $"Cannot cancel a request that is already {requestDto.Status}.";
                return RedirectToAction(nameof(Requests));
            }

            var request = _mapper.Map<BloodRequest>(requestDto);
            return View(request);
        }

        // POST: Hospital/CancelConfirmed/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelConfirmed(int id)
        {
            int hospitalId = GetCurrentHospitalId();
            var requestDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (requestDto == null || requestDto.HospitalId != hospitalId)
            {
                return NotFound();
            }

            try
            {
                var success = await _bloodRequestService.CancelRequestAsync(id, "Cancelled by hospital");
                if (success)
                {
                    TempData["SuccessMessage"] = $"Blood Request #{id} has been cancelled successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to cancel blood request.";
                }
                return RedirectToAction(nameof(Requests));
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Requests));
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error cancelling blood request #{RequestId}", id);
                TempData["ErrorMessage"] = "A database error occurred while cancelling the request.";
                return RedirectToAction(nameof(Requests));
            }
        }

        // GET: Hospital/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var requestDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (requestDto == null || requestDto.HospitalId != GetCurrentHospitalId())
            {
                return NotFound();
            }

            var request = _mapper.Map<BloodRequest>(requestDto);
            return View(request);
        }
    }
}
