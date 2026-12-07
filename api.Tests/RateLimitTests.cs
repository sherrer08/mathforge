using System.Net;

namespace MathForge.Api.Tests;

public class RateLimitTests
{
    [Fact]
    public async Task Per_client_limit_returns_429_with_retry_after()
    {
        using var app = new TestApp(
            FakeCompute.Returns(HttpStatusCode.OK, Responses.Success),
            new() { ["RateLimiting:PerMinute"] = "3" });

        for (var i = 0; i < 3; i++)
        {
            var allowed = await app.PostAsync("differentiate", new { expression = "x" });
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        var rejected = await app.PostAsync("differentiate", new { expression = "x" });

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
    }

    [Fact]
    public async Task Concurrency_limit_rejects_requests_while_compute_is_busy()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var compute = new FakeCompute(async _ =>
        {
            started.TrySetResult();
            await release.Task;
            return FakeCompute.Json(HttpStatusCode.OK, Responses.Success);
        });
        using var app = new TestApp(compute, new()
        {
            ["RateLimiting:MaxConcurrent"] = "1",
            ["RateLimiting:QueueLimit"] = "0",
        });

        var first = app.PostAsync("differentiate", new { expression = "x" });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var second = await app.PostAsync("differentiate", new { expression = "x^2" });

        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Contains("busy", await second.Content.ReadAsStringAsync());

        release.SetResult();
        Assert.Equal(HttpStatusCode.OK, (await first).StatusCode);
    }

    [Fact]
    public async Task Previews_have_their_own_limit_separate_from_solving()
    {
        var compute = FakeCompute.Returns(HttpStatusCode.OK, Responses.Success);
        using var app = new TestApp(compute, new() { ["RateLimiting:PerMinute"] = "1" });

        var solve = await app.PostAsync("differentiate", new { expression = "x" });
        var previews = new List<HttpResponseMessage>();
        for (var i = 0; i < 3; i++)
        {
            previews.Add(await app.PostAsync("preview", new { expression = $"x^{i}" }));
        }

        Assert.Equal(HttpStatusCode.OK, solve.StatusCode);
        Assert.All(previews, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Contains(compute.Requests, r => r.Path == "/preview");
    }
}