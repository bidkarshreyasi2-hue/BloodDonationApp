using System.Collections.Generic;
using System.Threading.Tasks;
using BloodDonationApp.Application.Common;
using BloodDonationApp.Application.DTOs;
using BloodDonationApp.Models;

namespace BloodDonationApp.Application.Interfaces
{
    public interface IBloodRequestService
    {
        Task<IEnumerable<BloodRequestDto>> GetAllRequestsAsync();
        Task<PagedResult<BloodRequestDto>> GetPagedRequestsAsync(int page = 1, int pageSize = 20, string? status = null, string? urgency = null);
        Task<IEnumerable<BloodRequestDto>> GetRequestsFilteredAsync(string? status, string? urgency);
        Task<IEnumerable<BloodRequestDto>> GetRequestsByHospitalIdAsync(int hospitalId);
        Task<BloodRequestDto?> GetRequestByIdAsync(int id);
        Task<BloodRequestDto> CreateRequestAsync(BloodRequestDto requestDto);
        Task<BloodRequestDto> UpdateRequestAsync(BloodRequestDto requestDto);
        Task<bool> ApproveRequestAsync(int id);
        Task<bool> RejectRequestAsync(int id);
        Task<bool> MakeEmergencyAsync(int id);
        Task<bool> AssignDonorAsync(int requestId, int donorId);
        Task<bool> CancelRequestAsync(int id, string? reason = null);
        Task<bool> UpdateStatusAsync(int id, RequestStatus newStatus, string? reason = null);
        void ValidateStatusTransition(RequestStatus currentStatus, RequestStatus newStatus);
    }
}
