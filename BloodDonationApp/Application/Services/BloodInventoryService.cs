using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using BloodDonationApp.Application.DTOs;
using BloodDonationApp.Application.Interfaces;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Models;

namespace BloodDonationApp.Application.Services
{
    public class BloodInventoryService : IBloodInventoryService
    {
        private const string BloodStockCacheKey = "PublicBloodStock_All";
        private readonly IBloodInventoryRepository _bloodInventoryRepository;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _memoryCache;

        public BloodInventoryService(
            IBloodInventoryRepository bloodInventoryRepository,
            IMapper mapper,
            IMemoryCache memoryCache)
        {
            _bloodInventoryRepository = bloodInventoryRepository;
            _mapper = mapper;
            _memoryCache = memoryCache;
        }

        public async Task<IEnumerable<BloodInventoryDto>> GetAllInventoryAsync()
        {
            if (_memoryCache.TryGetValue(BloodStockCacheKey, out IEnumerable<BloodInventoryDto>? cachedData) && cachedData != null)
            {
                return cachedData;
            }

            var inventory = await _bloodInventoryRepository.GetAllAsync();
            var dtos = _mapper.Map<IEnumerable<BloodInventoryDto>>(inventory).ToList();

            _memoryCache.Set(BloodStockCacheKey, dtos, TimeSpan.FromSeconds(30));

            return dtos;
        }

        public void ClearInventoryCache()
        {
            _memoryCache.Remove(BloodStockCacheKey);
        }

        public async Task<BloodInventoryDto?> GetInventoryByIdAsync(int id)
        {
            var item = await _bloodInventoryRepository.GetByIdAsync(id);
            if (item == null) return null;
            return _mapper.Map<BloodInventoryDto>(item);
        }

        public async Task<(bool Success, int OldUnits, string BloodType, DateTime LastUpdated, int UnitsReserved)> UpdateInventoryStockAsync(int id, int units)
        {
            if (units < 0) return (false, 0, string.Empty, DateTime.Now, 0);

            var inventory = await _bloodInventoryRepository.GetByIdAsync(id);
            if (inventory == null) return (false, 0, string.Empty, DateTime.Now, 0);

            int oldUnits = inventory.UnitsAvailable;
            string bloodType = inventory.BloodType;
            int unitsReserved = inventory.UnitsReserved;

            inventory.UnitsAvailable = units;
            inventory.LastUpdated = DateTime.Now;
            DateTime lastUpdated = inventory.LastUpdated;

            _bloodInventoryRepository.Update(inventory);
            await _bloodInventoryRepository.SaveChangesAsync();

            // Clear cache on inventory update
            ClearInventoryCache();

            return (true, oldUnits, bloodType, lastUpdated, unitsReserved);
        }
    }
}
