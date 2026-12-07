using MathForge.Api.Clients;
using MathForge.Api.Contracts;
using MathForge.Api.Setup;

namespace MathForge.Api.Endpoints;

public static class MathEndpoints
{
    public static IEndpointRouteBuilder MapMathEndpoints(this IEndpointRouteBuilder app)
    {
        var math = app.MapGroup("/api/math").RequireRateLimiting(RateLimitingSetup.MathPolicy);

        math.MapPost("/differentiate", (DifferentiateRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward(compute, "/differentiate", req, ct));

        math.MapPost("/integrate", (IntegrateRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward(compute, "/integrate", req, ct));

        math.MapPost("/limit", (LimitRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward(compute, "/limit", req, ct));

        math.MapPost("/solve", (SolveRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward(compute, "/solve", req, ct));

        math.MapPost("/simplify", (SimplifyRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward(compute, "/simplify", req, ct));

        math.MapPost("/matrix", (MatrixRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward(compute, "/matrix", req, ct));

        math.MapPost("/graph", (GraphRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward<GraphRequest, GraphResult>(compute, "/graph", req, ct));

        app.MapPost("/api/math/preview", (PreviewRequest req, ComputeClient compute, CancellationToken ct) =>
                Forward(compute, "/preview", req, ct))
            .RequireRateLimiting(RateLimitingSetup.PreviewPolicy);

        return app;
    }

    private static Task<IResult> Forward<TRequest>(
        ComputeClient compute, string path, TRequest request, CancellationToken ct) =>
        Forward<TRequest, MathResult>(compute, path, request, ct);

    private static async Task<IResult> Forward<TRequest, TResponse>(
        ComputeClient compute, string path, TRequest request, CancellationToken ct) where TResponse : class
    {
        var result = await compute.PostAsync<TRequest, TResponse>(path, request, ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.Problem(detail: result.Error, statusCode: result.StatusCode);
    }
}