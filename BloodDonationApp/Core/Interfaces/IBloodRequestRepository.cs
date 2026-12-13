using System.Collections.Generic;
using System.Threading.Tasks;
using BloodDonationApp.Application.Common;
using BloodDonationApp.Models;

namespace BloodDonationApp.Core.Interfaces
{
    public interface IBloodRequestRepository : IRepository<BloodRequest>
    {
        Task<IEnumerable<BloodRequest>> GetBloodRequestsWithFulfilledDonorAsync();
        Task<PagedResult<BloodRequest>> GetPagedBloodRequestsAsync(
            int page = 1,
            int pageSize = 20,
            RequestStatus? status = null,
            UrgencyLevel? urgency = null);
    }
}
