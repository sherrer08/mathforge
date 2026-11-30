using System.Threading.RateLimiting;

namespace MathForge.Api.Setup;

public static class RateLimitingSetup
{
    public const string MathPolicy = "math";

    public static IServiceCollection AddMathRateLimiting(this IServiceCollection services, IConfiguration config)
    {
        var perMinute = config.GetValue("RateLimiting:PerMinute", 20);
        var maxConcurrent = config.GetValue("RateLimiting:MaxConcurrent", 4);
        var queueLimit = config.GetValue("RateLimiting:QueueLimit", 8);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.Request.Path.StartsWithSegments("/api/math")
                    ? RateLimitPartition.GetConcurrencyLimiter("compute", _ => new ConcurrencyLimiterOptions
                    {
                        PermitLimit = maxConcurrent,
                        QueueLimit = queueLimit,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    })
                    : RateLimitPartition.GetNoLimiter("unlimited"));

            options.AddPolicy(MathPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = perMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));
            
            options.OnRejected = async (context, ct) =>
            {
                var http = context.HttpContext;
                string detail;

                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                    detail = "Too many requests. Please wait a moment and try again.";
                }
                else
                {
                    detail = "The server is busy. Please try again shortly.";
                }

                await Results.Problem(detail: detail, statusCode: StatusCodes.Status429TooManyRequests).ExecuteAsync(http);
            };
        });

        return services;
    }
}