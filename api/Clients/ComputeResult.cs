using MathForge.Api.Contracts;

namespace MathForge.Api.Clients;

public sealed record ComputeResult(MathResult? Value, int StatusCode, string? Error)
{
    public bool IsSuccess => Value is not null;

    public static ComputeResult Ok(MathResult value) => new(value, 200, null);

    public static ComputeResult Fail(int statusCode, string error) => new(null, statusCode, error);
}