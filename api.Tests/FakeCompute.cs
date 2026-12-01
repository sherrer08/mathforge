using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace MathForge.Api.Tests;

public sealed record RecordedRequest(string Path, string Body);

public sealed class FakeCompute(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    private readonly ConcurrentQueue<RecordedRequest> requests = new();

    public IReadOnlyCollection<RecordedRequest> Requests => requests;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct);
        requests.Enqueue(new RecordedRequest(request.RequestUri!.AbsolutePath, body));
        return await respond(request);
    }

    public static FakeCompute Returns(HttpStatusCode status, string json) =>
        new(_ => Task.FromResult(Json(status, json)));

    public static FakeCompute Throws(Exception exception) =>
        new(_ => Task.FromException<HttpResponseMessage>(exception));

    public static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}

public static class Responses
{
    public const string Success = """{"input_latex": "x^{2}", "result": "2*x", "result_latex": "2 x"}""";
}