using Microsoft.AspNetCore.Mvc;
using BloodDonationApp.Models;
using BloodDonationApp.Filters;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Application.DTOs;
using AutoMapper;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BloodDonationApp.Controllers
{
    [AuthFilter]
    public class BloodRequestController : Controller
    {
        private readonly IBloodRequestService _bloodRequestService;
        private readonly IMapper _mapper;

        public BloodRequestController(IBloodRequestService bloodRequestService, IMapper mapper)
        {
            _bloodRequestService = bloodRequestService;
            _mapper = mapper;
        }

        // GET: BloodRequest/Create
        public IActionResult Create(string bloodType)
        {
            var model = new BloodRequest();
            if (!string.IsNullOrEmpty(bloodType))
            {
                model.BloodType = bloodType.Replace(" ", "+").Trim();
            }
            return View(model);
        }

        // POST: BloodRequest/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientName,BloodType,Units,Hospital,City,ContactNumber,RequiredDate,UrgencyLevel,RequesterName,RequesterEmail,Diagnosis,IsAnonymous")] BloodRequest bloodRequest)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var requestDto = _mapper.Map<BloodRequestDto>(bloodRequest);
                    var created = await _bloodRequestService.CreateRequestAsync(requestDto);

                    TempData["SuccessMessage"] = $"Blood request #{created.Id} created successfully with status: {created.Status}.";
                    return RedirectToAction(nameof(Confirmation), new { id = created.Id });
                }
                return View(bloodRequest);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error creating blood request for patient {PatientName}", bloodRequest?.PatientName);
                TempData["ErrorMessage"] = "A database error occurred while submitting your blood request.";
                return RedirectToAction("Error", "Home");
            }
        }

        // GET: BloodRequest/Confirmation/5 (SRS 5.5)
        public async Task<IActionResult> Confirmation(int id)
        {
            var requestDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (requestDto == null)
            {
                return NotFound();
            }

            var request = _mapper.Map<BloodRequest>(requestDto);
            return View(request);
        }

        // GET: BloodRequest/Cancel/5 (SRS 5.5 - Asks for confirmation before cancelling)
        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
        {
            var requestDto = await _bloodRequestService.GetRequestByIdAsync(id);
            if (requestDto == null)
            {
                return NotFound();
            }

            if (requestDto.Status == RequestStatus.Fulfilled || requestDto.Status == RequestStatus.Cancelled)
            {
                TempData["ErrorMessage"] = $"Cannot cancel a request that is already {requestDto.Status}.";
                return RedirectToAction(nameof(List));
            }

            var request = _mapper.Map<BloodRequest>(requestDto);
            return View(request);
        }

        // POST: BloodRequest/CancelConfirmed/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelConfirmed(int id)
        {
            try
            {
                var success = await _bloodRequestService.CancelRequestAsync(id, "Cancelled by requester");
                if (success)
                {
                    TempData["SuccessMessage"] = $"Blood request #{id} has been cancelled successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to cancel blood request.";
                }
                return RedirectToAction(nameof(List));
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(List));
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error cancelling blood request {RequestId}", id);
                TempData["ErrorMessage"] = "A database error occurred while cancelling your request.";
                return RedirectToAction("Error", "Home");
            }
        }

        // GET: BloodRequest/List
        public async Task<IActionResult> List(int page = 1, int pageSize = 20)
        {
            try
            {
                var pagedDtos = await _bloodRequestService.GetPagedRequestsAsync(page, pageSize);
                var requests = _mapper.Map<List<BloodRequest>>(pagedDtos.Items);
                var pagedRequests = new BloodDonationApp.Application.Common.PagedResult<BloodRequest>
                {
                    Items = requests,
                    Page = pagedDtos.Page,
                    PageSize = pagedDtos.PageSize,
                    TotalCount = pagedDtos.TotalCount
                };
                return View(pagedRequests);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error loading blood requests list.");
                TempData["ErrorMessage"] = "A database error occurred while fetching the blood requests list.";
                return RedirectToAction("Error", "Home");
            }
        }
    }
}
