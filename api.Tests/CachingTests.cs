using System.Net;

namespace MathForge.Api.Tests;

public class CachingTests
{
    [Fact]
    public async Task Identical_requests_reach_compute_once()
    {
        var compute = FakeCompute.Returns(HttpStatusCode.OK, Responses.Success);
        using var app = new TestApp(compute);

        var first = await app.PostAsync("differentiate", new { expression = "x^2" });
        var second = await app.PostAsync("differentiate", new { expression = "x^2" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Single(compute.Requests);
    }

    [Fact]
    public async Task Different_problems_and_endpoints_are_cached_separately()
    {
        var compute = FakeCompute.Returns(HttpStatusCode.OK, Responses.Success);
        using var app = new TestApp(compute);

        await app.PostAsync("differentiate", new { expression = "x^2" });
        await app.PostAsync("differentiate", new { expression = "x^3" });
        await app.PostAsync("simplify", new { expression = "x^2" });

        Assert.Equal(3, compute.Requests.Count);
    }

    [Fact]
    public async Task Failures_are_not_cached()
    {
        var compute = FakeCompute.Returns(HttpStatusCode.UnprocessableEntity, """{"detail": "This limit does not exist."}""");
        using var app = new TestApp(compute);

        await app.PostAsync("limit", new { expression = "1/x", point = "0" });
        await app.PostAsync("limit", new { expression = "1/x", point = "0" });

        Assert.Equal(2, compute.Requests.Count);
    }
}