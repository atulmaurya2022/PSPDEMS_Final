using EMS.WebApp.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace EMS.WebApp.Services
{
    public class UserPlantService : IUserPlantService
    {
        private readonly ApplicationDbContext _db;
        private readonly IMemoryCache _cache;
        private readonly ILogger<UserPlantService> _logger;

        public UserPlantService(
            ApplicationDbContext db,
            IMemoryCache cache,
            ILogger<UserPlantService> logger)
        {
            _db = db;
            _cache = cache;
            _logger = logger;
        }

        public async Task<int?> GetUserPlantIdAsync(string? userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return null;

            var normalizedUser = userName.Trim();
            var cacheKey = $"UserPlantId_{normalizedUser.ToLowerInvariant()}";

            if (_cache.TryGetValue(cacheKey, out int? cachedPlantId))
            {
                return cachedPlantId;
            }

            try
            {
                var user = await _db.SysUsers
                    .AsNoTracking()
                    .Include(u => u.OrgPlant)
                    .FirstOrDefaultAsync(u =>
                        (u.adid == normalizedUser || u.email == normalizedUser || u.full_name == normalizedUser)
                        && u.is_active);

                var plantId = user?.plant_id;
                var plantCode = user?.OrgPlant?.plant_code;

                if (plantId.HasValue)
                {
                    var cacheOptions = new MemoryCacheEntryOptions
                    {
                        SlidingExpiration = TimeSpan.FromMinutes(10),
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60)
                    };
                    _cache.Set(cacheKey, plantId, cacheOptions);

                    if (!string.IsNullOrEmpty(plantCode))
                    {
                        _cache.Set($"UserPlantCode_{normalizedUser.ToLowerInvariant()}", plantCode, cacheOptions);
                    }
                }

                return plantId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resolving Plant ID for user {UserName}", userName);
                return null;
            }
        }

        public async Task<string?> GetUserPlantCodeAsync(string? userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return null;

            var normalizedUser = userName.Trim();
            var cacheKey = $"UserPlantCode_{normalizedUser.ToLowerInvariant()}";

            if (_cache.TryGetValue(cacheKey, out string? cachedPlantCode))
            {
                return cachedPlantCode;
            }

            try
            {
                var user = await _db.SysUsers
                    .AsNoTracking()
                    .Include(u => u.OrgPlant)
                    .FirstOrDefaultAsync(u =>
                        (u.adid == normalizedUser || u.email == normalizedUser || u.full_name == normalizedUser)
                        && u.is_active);

                var plantId = user?.plant_id;
                var plantCode = user?.OrgPlant?.plant_code;

                var cacheOptions = new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(10),
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(60)
                };

                if (!string.IsNullOrEmpty(plantCode))
                {
                    _cache.Set(cacheKey, plantCode, cacheOptions);
                }

                if (plantId.HasValue)
                {
                    _cache.Set($"UserPlantId_{normalizedUser.ToLowerInvariant()}", plantId, cacheOptions);
                }

                return plantCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resolving Plant Code for user {UserName}", userName);
                return null;
            }
        }
    }
}
