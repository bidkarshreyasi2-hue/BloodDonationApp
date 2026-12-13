using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using BloodDonationApp.Application.Common;
using BloodDonationApp.Application.DTOs;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Helpers;
using BloodDonationApp.Hubs;
using BloodDonationApp.Models;
using BloodDonationApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;

namespace BloodDonationApp.Application.Services
{
    public class BloodRequestService : IBloodRequestService
    {
        private readonly IBloodRequestRepository _bloodRequestRepository;
        private readonly IDonorRepository _donorRepository;
        private readonly IGoogleMapsService _googleMapsService;
        private readonly IDonorRecommendationService _recommendationService;
        private readonly IRepository<AuditLog> _auditLogRepository;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IMapper _mapper;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly INotificationQueue _notificationQueue;

        public BloodRequestService(
            IBloodRequestRepository bloodRequestRepository,
            IDonorRepository donorRepository,
            IGoogleMapsService googleMapsService,
            IDonorRecommendationService recommendationService,
            IRepository<AuditLog> auditLogRepository,
            IHubContext<NotificationHub> hubContext,
            IMapper mapper,
            IHttpContextAccessor httpContextAccessor,
            INotificationQueue notificationQueue)
        {
            _bloodRequestRepository = bloodRequestRepository;
            _donorRepository = donorRepository;
            _googleMapsService = googleMapsService;
            _recommendationService = recommendationService;
            _auditLogRepository = auditLogRepository;
            _hubContext = hubContext;
            _mapper = mapper;
            _httpContextAccessor = httpContextAccessor;
            _notificationQueue = notificationQueue;
        }

        public void ValidateStatusTransition(RequestStatus currentStatus, RequestStatus newStatus)
        {
            bool isValid = (currentStatus == RequestStatus.Open && (newStatus == RequestStatus.Matched || newStatus == RequestStatus.Cancelled))
                        || (currentStatus == RequestStatus.Matched && (newStatus == RequestStatus.Fulfilled || newStatus == RequestStatus.Cancelled));

            if (!isValid)
            {
                throw new InvalidOperationException(
                    $"Invalid status transition from {currentStatus} to {newStatus}. Allowed transitions are Open -> Matched, Open -> Cancelled, Matched -> Fulfilled, Matched -> Cancelled.");
            }
        }

        public async Task<IEnumerable<BloodRequestDto>> GetAllRequestsAsync()
        {
            var requests = await _bloodRequestRepository.GetBloodRequestsWithFulfilledDonorAsync();
            return _mapper.Map<IEnumerable<BloodRequestDto>>(requests);
        }

        public async Task<PagedResult<BloodRequestDto>> GetPagedRequestsAsync(int page = 1, int pageSize = 20, string? status = null, string? urgency = null)
        {
            RequestStatus? parsedStatus = null;
            if (!string.IsNullOrEmpty(status))
            {
                if (Enum.TryParse<RequestStatus>(status, true, out var st))
                {
                    parsedStatus = st;
                }
                else if (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) ||
                         status.Equals("Approved", StringComparison.OrdinalIgnoreCase) ||
                         status.Equals("Emergency", StringComparison.OrdinalIgnoreCase))
                {
                    parsedStatus = RequestStatus.Open;
                }
                else if (status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
                {
                    parsedStatus = RequestStatus.Cancelled;
                }
            }

            UrgencyLevel? parsedUrgency = null;
            if (!string.IsNullOrEmpty(urgency) && Enum.TryParse<UrgencyLevel>(urgency, true, out var urg))
            {
                parsedUrgency = urg;
            }

            var pagedRequests = await _bloodRequestRepository.GetPagedBloodRequestsAsync(page, pageSize, parsedStatus, parsedUrgency);
            var dtos = _mapper.Map<List<BloodRequestDto>>(pagedRequests.Items);

            return new PagedResult<BloodRequestDto>
            {
                Items = dtos,
                Page = pagedRequests.Page,
                PageSize = pagedRequests.PageSize,
                TotalCount = pagedRequests.TotalCount
            };
        }

        public async Task<IEnumerable<BloodRequestDto>> GetRequestsFilteredAsync(string? status, string? urgency)
        {
            var requests = await _bloodRequestRepository.GetBloodRequestsWithFulfilledDonorAsync();

            if (!string.IsNullOrEmpty(status))
            {
                if (Enum.TryParse<RequestStatus>(status, true, out var parsedStatus))
                {
                    requests = requests.Where(r => r.Status == parsedStatus);
                }
                else if (status.Equals("Pending", StringComparison.OrdinalIgnoreCase) ||
                         status.Equals("Approved", StringComparison.OrdinalIgnoreCase) ||
                         status.Equals("Emergency", StringComparison.OrdinalIgnoreCase))
                {
                    requests = requests.Where(r => r.Status == RequestStatus.Open);
                }
                else if (status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
                {
                    requests = requests.Where(r => r.Status == RequestStatus.Cancelled);
                }
            }

            if (!string.IsNullOrEmpty(urgency) && Enum.TryParse<UrgencyLevel>(urgency, true, out var urgencyEnum))
            {
                requests = requests.Where(r => r.UrgencyLevel == urgencyEnum);
            }

            return _mapper.Map<IEnumerable<BloodRequestDto>>(requests);
        }

        public async Task<IEnumerable<BloodRequestDto>> GetRequestsByHospitalIdAsync(int hospitalId)
        {
            var allRequests = await _bloodRequestRepository.GetBloodRequestsWithFulfilledDonorAsync();
            var hospitalRequests = allRequests.Where(r => r.HospitalId == hospitalId);
            return _mapper.Map<IEnumerable<BloodRequestDto>>(hospitalRequests);
        }

        public async Task<BloodRequestDto?> GetRequestByIdAsync(int id)
        {
            var request = await _bloodRequestRepository.GetByIdAsync(id);
            if (request == null) return null;
            return _mapper.Map<BloodRequestDto>(request);
        }

        public async Task<BloodRequestDto> CreateRequestAsync(BloodRequestDto requestDto)
        {
            var bloodRequest = _mapper.Map<BloodRequest>(requestDto);

            var requestAddr = $"{bloodRequest.Hospital}, {bloodRequest.City}";
            var coords = await _googleMapsService.GeocodeAddressAsync(requestAddr);
            if (coords.HasValue)
            {
                bloodRequest.Latitude = coords.Value.Latitude;
                bloodRequest.Longitude = coords.Value.Longitude;
            }

            bloodRequest.Status = RequestStatus.Open;
            bloodRequest.CreatedAt = DateTime.UtcNow;

            await _bloodRequestRepository.AddAsync(bloodRequest);
            await _bloodRequestRepository.SaveChangesAsync();

            // Write audit log entry for request creation
            AuditService.LogAction(
                null,
                _httpContextAccessor?.HttpContext,
                "CreateRequest",
                "BloodRequest",
                bloodRequest.Id,
                $"Created blood request #{bloodRequest.Id} for patient {bloodRequest.PatientName} ({bloodRequest.BloodType}, {bloodRequest.Units} units) with status {bloodRequest.Status}."
            );

            // Dispatch notification job to background channel worker
            await _notificationQueue.QueueNotificationAsync(new BloodRequestNotificationJob(bloodRequest.Id));

            return _mapper.Map<BloodRequestDto>(bloodRequest);
        }

        public async Task<BloodRequestDto> UpdateRequestAsync(BloodRequestDto requestDto)
        {
            var existing = await _bloodRequestRepository.GetByIdAsync(requestDto.Id);
            if (existing == null)
            {
                throw new InvalidOperationException($"Blood request #{requestDto.Id} not found.");
            }

            if (existing.Status == RequestStatus.Fulfilled || existing.Status == RequestStatus.Cancelled)
            {
                throw new InvalidOperationException($"Cannot modify a request that is already {existing.Status}.");
            }

            existing.PatientName = requestDto.PatientName;
            existing.BloodType = requestDto.BloodType;
            existing.Units = requestDto.Units;
            existing.Hospital = requestDto.Hospital;
            existing.City = requestDto.City;
            existing.ContactNumber = requestDto.ContactNumber;
            existing.RequiredDate = requestDto.RequiredDate;
            existing.Diagnosis = requestDto.Diagnosis;
            existing.RequesterName = requestDto.RequesterName;
            existing.RequesterEmail = requestDto.RequesterEmail;

            if (Enum.TryParse<UrgencyLevel>(requestDto.UrgencyLevel, true, out var urgency))
            {
                existing.UrgencyLevel = urgency;
            }

            _bloodRequestRepository.Update(existing);
            await _bloodRequestRepository.SaveChangesAsync();

            AuditService.LogAction(
                null,
                _httpContextAccessor?.HttpContext,
                "UpdateRequest",
                "BloodRequest",
                existing.Id,
                $"Updated blood request #{existing.Id} details."
            );

            return _mapper.Map<BloodRequestDto>(existing);
        }

        public async Task<bool> UpdateStatusAsync(int id, RequestStatus newStatus, string? reason = null)
        {
            var request = await _bloodRequestRepository.GetByIdAsync(id);
            if (request == null) return false;

            var oldStatus = request.Status;
            if (oldStatus == newStatus) return true;

            ValidateStatusTransition(oldStatus, newStatus);

            request.Status = newStatus;
            if (newStatus == RequestStatus.Fulfilled)
            {
                request.FulfilledAt = DateTime.UtcNow;
            }

            _bloodRequestRepository.Update(request);
            await _bloodRequestRepository.SaveChangesAsync();

            // Write audit log entry for status change
            AuditService.LogAction(
                null,
                _httpContextAccessor?.HttpContext,
                "StatusChange",
                "BloodRequest",
                request.Id,
                $"Changed status of request #{request.Id} from {oldStatus} to {newStatus}" +
                (!string.IsNullOrWhiteSpace(reason) ? $". Reason: {reason}" : ".")
            );

            return true;
        }

        public async Task<bool> CancelRequestAsync(int id, string? reason = null)
        {
            return await UpdateStatusAsync(id, RequestStatus.Cancelled, reason ?? "Request cancelled");
        }

        public async Task<bool> ApproveRequestAsync(int id)
        {
            var request = await _bloodRequestRepository.GetByIdAsync(id);
            if (request == null) return false;

            // In open state, approving confirms its active status
            AuditService.LogAction(
                null,
                _httpContextAccessor?.HttpContext,
                "ApproveRequest",
                "BloodRequest",
                request.Id,
                $"Approved blood request #{request.Id} for {request.PatientName}. Status is {request.Status}."
            );

            return true;
        }

        public async Task<bool> RejectRequestAsync(int id)
        {
            return await CancelRequestAsync(id, "Rejected by administrator");
        }

        public async Task<bool> MakeEmergencyAsync(int id)
        {
            var request = await _bloodRequestRepository.GetByIdAsync(id);
            if (request == null) return false;

            request.UrgencyLevel = UrgencyLevel.Critical;
            _bloodRequestRepository.Update(request);
            await _bloodRequestRepository.SaveChangesAsync();

            AuditService.LogAction(
                null,
                _httpContextAccessor?.HttpContext,
                "MakeEmergency",
                "BloodRequest",
                request.Id,
                $"Elevated blood request #{request.Id} for {request.PatientName} to Emergency (Critical urgency). Status is {request.Status}."
            );

            await _notificationQueue.QueueNotificationAsync(new BloodRequestNotificationJob(request.Id));
            return true;
        }

        public async Task<bool> AssignDonorAsync(int requestId, int donorId)
        {
            var request = await _bloodRequestRepository.GetByIdAsync(requestId);
            var donor = await _donorRepository.GetByIdAsync(donorId);

            if (request == null || donor == null) return false;

            var oldStatus = request.Status;

            // If it was Open, transition to Matched
            if (request.Status == RequestStatus.Open)
            {
                ValidateStatusTransition(oldStatus, RequestStatus.Matched);
                request.Status = RequestStatus.Matched;
            }
            else if (request.Status != RequestStatus.Matched)
            {
                ValidateStatusTransition(oldStatus, RequestStatus.Matched);
            }

            request.FulfilledBy = donor.Id;

            _bloodRequestRepository.Update(request);
            await _bloodRequestRepository.SaveChangesAsync();

            AuditService.LogAction(
                null,
                _httpContextAccessor?.HttpContext,
                "AssignDonor",
                "BloodRequest",
                request.Id,
                $"Assigned Donor #{donor.Id} ({donor.Name}) to request #{request.Id}. Status changed from {oldStatus} to {request.Status}."
            );

            return true;
        }
    }
}
