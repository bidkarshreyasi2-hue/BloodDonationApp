using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using BloodDonationApp.Application.Common;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Data;
using BloodDonationApp.Models;

namespace BloodDonationApp.Infrastructure.Repositories
{
    public class BloodRequestRepository : Repository<BloodRequest>, IBloodRequestRepository
    {
        public BloodRequestRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<IEnumerable<BloodRequest>> GetBloodRequestsWithFulfilledDonorAsync()
        {
            return await _dbSet
                .AsNoTracking()
                .Include(br => br.FulfilledByDonor)
                .OrderByDescending(br => br.CreatedAt)
                .ToListAsync();
        }

        public async Task<PagedResult<BloodRequest>> GetPagedBloodRequestsAsync(
            int page = 1,
            int pageSize = 20,
            RequestStatus? status = null,
            UrgencyLevel? urgency = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            IQueryable<BloodRequest> query = _dbSet
                .AsNoTracking()
                .Include(br => br.FulfilledByDonor);

            if (status.HasValue)
            {
                query = query.Where(br => br.Status == status.Value);
            }

            if (urgency.HasValue)
            {
                query = query.Where(br => br.UrgencyLevel == urgency.Value);
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(br => br.UrgencyLevel)
                .ThenByDescending(br => br.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<BloodRequest>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
    }
}
