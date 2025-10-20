using System.Threading.Tasks;
using business_data_handler.Interfaces;
using RedisRDB.Classes;

namespace business_data_handler.Services
{
    public class RedisCacheService 
    {
        private readonly Redis _redis;

        public RedisCacheService(Microsoft.Extensions.Logging.ILogger? logger = null, string? appSettingsFile = "appsettings.json")
        {
            _redis = new Redis(logger, appSettingsFile);
        }

        public async Task<string?> GetAsync(string key)
        {
            var value = await _redis.GetKeyAsync(key);
            return value;
        }

        public async Task SetAsync(string key, string value)
        {
            await _redis.SetKeyAsync(key, value);
        }

        public async Task<bool> DeleteAsync(string key)
        {
            return await _redis.DeleteKeyAsync(key);
        }
    }
}
