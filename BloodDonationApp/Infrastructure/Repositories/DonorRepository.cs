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
    public class DonorRepository : Repository<Donor>, IDonorRepository
    {
        public DonorRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<Donor?> GetDonorByEmailAsync(string email)
        {
            return await _dbSet.FirstOrDefaultAsync(d => d.Email.ToLower() == email.ToLower());
        }

        public async Task<Donor?> GetDonorByTokenAsync(string token)
        {
            return await _dbSet.FirstOrDefaultAsync(d => d.VerificationToken == token);
        }

        public async Task<Donor?> GetDonorWithBadgesAndRecordsAsync(int id)
        {
            return await _dbSet
                .Include(d => d.DonorBadges)
                    .ThenInclude(db => db.Badge)
                .Include(d => d.DonationRecords)
                .Include(d => d.RedeemedRewards)
                    .ThenInclude(rr => rr.Reward)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<IEnumerable<Donor>> GetTopDonorsAsync(int count)
        {
            return await _dbSet
                .AsNoTracking()
                .Include(d => d.DonationRecords)
                .Include(d => d.DonorBadges)
                .OrderByDescending(d => d.LifetimePoints)
                .Take(count)
                .ToListAsync();
        }

        public async Task<PagedResult<Donor>> GetPagedDonorsAsync(int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;

            var query = _dbSet.AsNoTracking();
            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(d => d.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Donor>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
    }
}
