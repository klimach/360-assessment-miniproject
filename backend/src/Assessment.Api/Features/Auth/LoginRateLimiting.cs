using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Assessment.Api.Features.Auth
{
    public static class LoginRateLimiting
    {
        public const string PolicyName = "login";

        public static IServiceCollection AddLoginRateLimiting(this IServiceCollection services)
        {
            services.AddOptions<LoginRateLimitOptions>()
                .BindConfiguration(LoginRateLimitOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddRateLimiter(limiter =>
            {
                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                limiter.OnRejected = (context, _) =>
                {
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                    }

                    return ValueTask.CompletedTask;
                };

                limiter.AddPolicy(PolicyName, httpContext =>
                {
                    var options = httpContext.RequestServices.GetRequiredService<IOptions<LoginRateLimitOptions>>().Value;
                    var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                    return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.PermitLimit,
                        Window = options.Window,
                        QueueLimit = 0
                    });
                });
            });

            return services;
        }
    }
}
