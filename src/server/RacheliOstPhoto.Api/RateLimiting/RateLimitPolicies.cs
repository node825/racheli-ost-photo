using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace RacheliOstPhoto.Api.RateLimiting;

/// <summary>Per-IP fixed windows for the three anonymous write endpoints. Rejections are ProblemDetails.</summary>
public static class RateLimitPolicies
{
    public const string Booking = "booking";
    public const string Login = "login";
    public const string ClientLogs = "client-logs";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(Booking, http => PerIpPerMinute(http, permitLimit: 5));
            options.AddPolicy(Login, http => PerIpPerMinute(http, permitLimit: 10));
            options.AddPolicy(ClientLogs, http => PerIpPerMinute(http, permitLimit: 30));

            options.OnRejected = static async (context, cancellationToken) =>
            {
                var http = context.HttpContext;
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    http.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                var problem = Errors.ApiProblems.Create(
                    StatusCodes.Status429TooManyRequests,
                    "Too many requests",
                    "rate-limit",
                    "rate_limit.exceeded",
                    "Please wait a minute before trying again.",
                    http);

                await http.RequestServices
                    .GetRequiredService<IProblemDetailsService>()
                    .WriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem });
            };
        });

        return services;
    }

    private static RateLimitPartition<string> PerIpPerMinute(HttpContext http, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            });
}
