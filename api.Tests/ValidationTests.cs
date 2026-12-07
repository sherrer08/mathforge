using System.Net;

namespace MathForge.Api.Tests;

public class ValidationTests
{
    [Theory]
    [InlineData("differentiate", """{}""", "The Expression field is required")]
    [InlineData("differentiate", """{"expression": "x", "order": 11}""", "between 1 and 10")]
    [InlineData("differentiate", """{"expression": "x", "variable": "xy"}""", "single letter")]
    [InlineData("integrate", """{"expression": "x", "lower": "0"}""", "both lower and upper")]
    [InlineData("limit", """{"expression": "x", "point": "0", "direction": "up"}""", "Direction must be")]
    [InlineData("simplify", """{"expression": "x", "operation": "differentiate"}""", "Operation must be")]
    [InlineData("matrix", """{"matrix": [["1","2"],["3"]], "operation": "transpose"}""", "same number of entries")]
    [InlineData("matrix", """{"matrix": [["1","2","3"],["4","5","6"]], "operation": "determinant"}""", "requires a square matrix")]
    [InlineData("graph", """{"expression": "x", "xMin": 5, "xMax": 5}""", "less than XMax")]
    public async Task Invalid_requests_are_rejected_before_reaching_compute(string endpoint, string json, string message)
    {
        var compute = FakeCompute.Returns(HttpStatusCode.OK, Responses.Success);
        using var app = new TestApp(compute);

        var response = await app.PostJsonAsync(endpoint, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync());
        Assert.Empty(compute.Requests);
    }

    [Fact]
    public async Task Expression_limit_matches_compute_200_accepted_201_rejected()
    {
        var compute = FakeCompute.Returns(HttpStatusCode.OK, Responses.Success);
        using var app = new TestApp(compute);

        var atLimit = await app.PostAsync("differentiate", new { expression = new string('x', 200) });
        var overLimit = await app.PostAsync("differentiate", new { expression = new string('x', 201) });

        Assert.Equal(HttpStatusCode.OK, atLimit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, overLimit.StatusCode);
        Assert.Single(compute.Requests);
    }
}