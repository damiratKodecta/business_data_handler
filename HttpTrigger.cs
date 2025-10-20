using Polly;
using Polly.CircuitBreaker;
using Azure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json.Serialization.Metadata;

using System.Text.Json;



namespace business_data_handler
{
    public class HttpTrigger
    {
        private readonly Interfaces.IMoodysService _moodysService;
        private readonly Services.RedisCacheService _cacheService;
        private readonly Interfaces.IDatabaseService _databaseService;

        public HttpTrigger(Interfaces.IMoodysService moodysService, Services.RedisCacheService cacheService, Interfaces.IDatabaseService databaseService)
        {
            _moodysService = moodysService;
            _cacheService = cacheService;
            _databaseService = databaseService;
        }

        [Function("HttpTrigger")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req,
            FunctionContext executionContext)
        {
            var logger = executionContext.GetLogger("HttpTrigger");
            logger.LogInformation("C# HTTP trigger function processed a request.");

            // Circuit breaker policies
            var breakerPolicy = Policy
                .Handle<Exception>()
                .CircuitBreakerAsync(3, TimeSpan.FromSeconds(30));

            try
            {
                if (!int.TryParse(req.Query.Get("businessId"), out int businessId))
                {
                    var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                    await badResponse.WriteStringAsync("Please pass a valid integer businessId on the query string");
                    return badResponse;
                }
               

                // Try to get data from cache
                string? cachedData = null;
                try
                {
                    cachedData = await breakerPolicy.ExecuteAsync(() => _cacheService.GetAsync(businessId.ToString()));
                    logger.LogInformation($"GetAsync completed data for businessId: {businessId.ToString()}");

                }
                catch (BrokenCircuitException)
                {
                    logger.LogWarning($"Redis circuit breaker is OPEN for businessId: {businessId}");
                    var redisBreakerResponse = req.CreateResponse(HttpStatusCode.ServiceUnavailable);
                    await redisBreakerResponse.WriteStringAsync($"Redis service unavailable due to circuit breaker.");
                    return redisBreakerResponse;
                }
                catch (Exception redisEx)
                {
                    logger.LogError(redisEx, $"Redis error for businessId: {businessId}: {redisEx.Message}");
                    var redisErrorResponse = req.CreateResponse(HttpStatusCode.ServiceUnavailable);
                    await redisErrorResponse.WriteStringAsync($"Redis error: {redisEx.Message}");
                    return redisErrorResponse;
                }

                if (!string.IsNullOrEmpty(cachedData))
                {
                    logger.LogInformation($"Cache hit for businessId: {businessId}");
                    var cacheResponse = req.CreateResponse(HttpStatusCode.OK);
                    await cacheResponse.WriteStringAsync(cachedData);
                    return cacheResponse;
                }

                // Cache miss: fetch from Moodys, save to cache and DB
                logger.LogInformation($"Cache miss for businessId: {businessId}, fetching from Moodys...");


                string? moodysData = null;
                try
                {
                    moodysData = await breakerPolicy.ExecuteAsync(() => _moodysService.FetchDataAsync(businessId));
                    logger.LogInformation($"Moodys service fetched data for businessId: {businessId}");
                }
                catch (BrokenCircuitException)
                {
                    logger.LogWarning($"Moodys circuit breaker is OPEN for businessId: {businessId}");
                    var moodysBreakerResponse = req.CreateResponse(HttpStatusCode.ServiceUnavailable);
                    await moodysBreakerResponse.WriteStringAsync($"Moodys service unavailable due to circuit breaker.");
                    return moodysBreakerResponse;
                }
                catch (Exception moodysEx)
                {
                    logger.LogError(moodysEx, $"Moodys service error for businessId: {businessId}: {moodysEx.Message}");
                    var moodysErrorResponse = req.CreateResponse(HttpStatusCode.ServiceUnavailable);
                    await moodysErrorResponse.WriteStringAsync($"Moodys service error: {moodysEx.Message}");
                    return moodysErrorResponse;
                }

                if (!string.IsNullOrEmpty(moodysData))
                {
                    // Save to cache
                    try
                    {
                        await breakerPolicy.ExecuteAsync(() => _cacheService.SetAsync(businessId.ToString(), moodysData));
                        logger.LogInformation($"SetAsync completed data for businessId: {businessId.ToString()}");
                    }
                    catch (BrokenCircuitException)
                    {
                        logger.LogWarning($"Redis SET circuit breaker is OPEN for businessId: {businessId}");
                        // Continue, don't fail request if cache set fails
                    }
                    catch (Exception redisSetEx)
                    {
                        logger.LogError(redisSetEx, $"Redis set error for businessId: {businessId}: {redisSetEx.Message}");
                        // Continue, don't fail request if cache set fails
                    }
                    // Save to database
                    try
                    {
                        await breakerPolicy.ExecuteAsync(() => _databaseService.PersistDataAsync(moodysData));
                        logger.LogInformation($"PersistDataAsync completed data for businessId: {businessId}");
                    }
                    catch (BrokenCircuitException)
                    {
                        logger.LogWarning($"DB persist circuit breaker is OPEN for businessId: {businessId}");
                        // Continue, don't fail request if DB persist fails
                    }
                    catch (Exception dbEx)
                    {
                        logger.LogError(dbEx, $"Database persist error for businessId: {businessId}: {dbEx.Message}");
                        // Continue, don't fail request if DB persist fails
                    }
                    var okResponse = req.CreateResponse(HttpStatusCode.OK);
                    await okResponse.WriteStringAsync(JsonSerializer.Serialize(JsonSerializer.Deserialize<BusinessData>(moodysData)!));
                    return okResponse;
                }

                var notFoundResponse = req.CreateResponse(HttpStatusCode.NotFound);
                await notFoundResponse.WriteStringAsync($"No data found for businessId: {businessId}");
                return notFoundResponse;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error processing request for businessId: {ex.Message}");
                var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
                await errorResponse.WriteStringAsync($"Internal server error: {ex.Message}");
                return errorResponse;
            }
        }
    }
}
