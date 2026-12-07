using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathForge.Api.Tests;

public class ForwardingTests
{
    [Fact]
    public async Task Success_is_returned_in_camelCase()
    {
        using var app = new TestApp(FakeCompute.Returns(HttpStatusCode.OK, Responses.Success));

        var response = await app.PostAsync("differentiate", new { expression = "x^2" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("x^{2}", body.GetProperty("inputLatex").GetString());
        Assert.Equal("2 x", body.GetProperty("resultLatex").GetString());
    }

    [Fact]
    public async Task Request_reaches_the_matching_compute_path_with_defaults_filled_in()
    {
        var compute = FakeCompute.Returns(HttpStatusCode.OK, Responses.Success);
        using var app = new TestApp(compute);

        await app.PostAsync("differentiate", new { expression = "x^2" });

        var sent = Assert.Single(compute.Requests);
        Assert.Equal("/differentiate", sent.Path);
        using var json = JsonDocument.Parse(sent.Body);
        Assert.Equal("x^2", json.RootElement.GetProperty("expression").GetString());
        Assert.Equal("x", json.RootElement.GetProperty("variable").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("order").GetInt32());
    }

    [Theory]
    [InlineData(400, "'__import__' is not allowed.")]
    [InlineData(422, "This integral does not converge.")]
    public async Task User_facing_errors_are_passed_through(int status, string detail)
    {
        var body = JsonSerializer.Serialize(new { detail });
        using var app = new TestApp(FakeCompute.Returns((HttpStatusCode)status, body));

        var response = await app.PostAsync("differentiate", new { expression = "x" });

        Assert.Equal(status, (int)response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(detail, problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Unexpected_compute_errors_become_502_without_leaking_details()
    {
        var secret = """{"detail": "Traceback: /app/main.py line 42"}""";
        using var app = new TestApp(FakeCompute.Returns(HttpStatusCode.InternalServerError, secret));

        var response = await app.PostAsync("differentiate", new { expression = "x" });

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.DoesNotContain("Traceback", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unreachable_compute_returns_503()
    {
        using var app = new TestApp(FakeCompute.Throws(new HttpRequestException("Connection refused")));

        var response = await app.PostAsync("differentiate", new { expression = "x" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Graph_results_keep_null_for_undefined_points()
    {
        var graph = """{"input_latex": "\\frac{1}{x}", "x": [-1, 0, 1], "y": [-1, null, 1]}""";
        var compute = FakeCompute.Returns(HttpStatusCode.OK, graph);
        using var app = new TestApp(compute);

        var response = await app.PostAsync("graph", new { expression = "1/x", xMin = -1, xMax = 1, points = 3 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, body.GetProperty("y")[1].ValueKind);
        Assert.Equal(-1, body.GetProperty("y")[0].GetDouble());

        var sent = Assert.Single(compute.Requests);
        Assert.Equal("/graph", sent.Path);
        Assert.Contains("\"x_min\"", sent.Body);
    }
}