using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace MathForge.Api.Setup;

public static class RateLimitingSetup
{
    public const string MathPolicy = "math";
    public const string PreviewPolicy = "preview";

    public static IServiceCollection AddMathRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitSettings>().BindConfiguration("RateLimiting");

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                if (!context.Request.Path.StartsWithSegments("/api/math"))
                {
                    return RateLimitPartition.GetNoLimiter("unlimited");
                }

                var settings = SettingsFor(context);
                return RateLimitPartition.GetConcurrencyLimiter("compute", _ => new ConcurrencyLimiterOptions
                {
                    PermitLimit = settings.MaxConcurrent,
                    QueueLimit = settings.QueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                });
            });

            options.AddPolicy(MathPolicy, context =>
            {
                var settings = SettingsFor(context);
                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.PerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    });
            });

            options.AddPolicy(PreviewPolicy, context =>
            {
                var settings = SettingsFor(context);
                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.PreviewPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }
                );
            });
            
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

    private static RateLimitSettings SettingsFor(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value;
}