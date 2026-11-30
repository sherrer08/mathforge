using MathForge.Api.Clients;
using MathForge.Api.Contracts;

namespace MathForge.Api.Endpoints;

public static class MathEndpoints
{
    public static IEndpointRouteBuilder MapMathEndpoints(this IEndpointRouteBuilder app)
    {
        var math = app.MapGroup("/api/math");

        math.MapPost("/differentiate", (DifferentiateRequest req, ComputeClient compute, CancellationToken ct) =>
            Forward(compute, "/differentiate", req, ct));

        return app;
    }

    private static async Task<IResult> Forward<TRequest>(ComputeClient compute, string path, TRequest request, CancellationToken ct)
    {
        var result = await compute.PostAsync(path, request, ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.Problem(detail: result.Error, statusCode: result.StatusCode);
    }
}