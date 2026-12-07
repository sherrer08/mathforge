namespace MathForge.Api.Setup;

public sealed class RateLimitSettings
{
    public int PerMinute { get; set; } = 20;
    public int MaxConcurrent { get; set; } = 4;
    public int QueueLimit { get; set; } = 8;
    public int PreviewPerMinute { get; set; } = 60;
}