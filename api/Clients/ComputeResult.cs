using MathForge.Api.Contracts;

namespace MathForge.Api.Clients;

public sealed record ComputeResult<T>(T? Value, int StatusCode, string? Error) where T : class
{
    public bool IsSuccess => Value is not null;

    public static ComputeResult<T> Ok(T value) => new(value, 200, null);

    public static ComputeResult<T> Fail(int statusCode, string error) => new(null, statusCode, error);
}