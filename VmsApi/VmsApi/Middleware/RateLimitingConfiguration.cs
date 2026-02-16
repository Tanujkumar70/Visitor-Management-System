using System.Threading.RateLimiting;

namespace VmsApi.Middleware
{
    public static class RateLimitingConfiguration
    {
        /// <summary>
        /// Configures the Rate Limiter for 4 requests per second.
        /// Uses a combination of IP and User-Agent to handle Shared Public IP scenarios.
        /// </summary>
        public static void AddApiRateLimiter(this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                // We use PartitionedLimiter to differentiate between users
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    // 1. Get the remote IP address
                    var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown-ip";

                    // 2. Get the User-Agent (the "selected code" context)
                    var userAgent = httpContext.Request.Headers.UserAgent.ToString() ?? "no-agent";

                    // 3. Combine IP + UserAgent as the Partition Key.
                    // This ensures that two different devices behind the same Shared Public IP
                    // get their own unique 4 req/sec quota.
                    var combinedKey = $"{remoteIp}_{userAgent}";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: combinedKey,
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            AutoReplenishment = true,
                            PermitLimit = 4,
                            Window = TimeSpan.FromSeconds(1),
                            QueueLimit = 0
                        });
                });

                // Custom response when a client hits the limit
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.ContentType = "application/json";
                    await context.HttpContext.Response.WriteAsync(
                        "{\"error\": \"Too many requests. Limit is 4 per second per device.\"}",
                        cancellationToken: token);
                };
            });
        }

        public static void UseApiRateLimiter(this IApplicationBuilder app)
        {
            app.UseRateLimiter();
        }
    }
}
