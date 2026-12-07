using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;
using MathForge.Api.Contracts;
using Microsoft.AspNetCore.Mvc.TagHelpers.Cache;
using Microsoft.AspNetCore.Identity.Data;

namespace MathForge.Api.Clients;

public record ComputeHealth(string Status, string Service, string Sympy);

public class ComputeClient(HttpClient http, IMemoryCache cache, ILogger<ComputeClient> logger)
{
    private static readonly JsonSerializerOptions ComputeJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private static readonly MemoryCacheEntryOptions CacheEntry = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1),
        Size = 1,
    };

    public Task<ComputeHealth?> GetHealthAsync(CancellationToken ct = default) => http.GetFromJsonAsync<ComputeHealth>("/health", ct);

    public Task<ComputeResult<MathResult>> PostAsync<TRequest>(string path, TRequest request, CancellationToken ct) =>
        PostAsync<TRequest, MathResult>(path, request, ct);

    public async Task<ComputeResult<TResponse>> PostAsync<TRequest, TResponse>(
        string path, TRequest request, CancellationToken ct) where TResponse : class
    {
        var key = CacheKey(path, request);
        if (cache.TryGetValue(key, out TResponse? cached) && cached is not null)
        {
            return ComputeResult<TResponse>.Ok(cached);
        }

        var result = await SendAsync<TRequest, TResponse>(path, request, ct);
        if (result.IsSuccess)
        {
            cache.Set(key, result.Value, CacheEntry);
        }

        return result;
    }

    private async Task<ComputeResult<TResponse>> SendAsync<TRequest, TResponse>(string path, TRequest request, CancellationToken ct) where TResponse : class
    {
        try
        {
            using var response = await http.PostAsJsonAsync(path, request, ComputeJson, ct);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<TResponse>(ComputeJson, ct);
                return result is not null
                    ? ComputeResult<TResponse>.Ok(result)
                    : ComputeResult<TResponse>.Fail(502, "The compute service returned an empty result.");
            }

            var status = (int)response.StatusCode;
            if (status is 400 or 422)
            {
                return ComputeResult<TResponse>.Fail(status, await ReadDetailAsync(response, ct));
            }

            logger.LogError("Compute returned {Status} for {Path}", status, path);
            return ComputeResult<TResponse>.Fail(502, "The compute service returned an unexpected error.");
        }
        catch(Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Compute service unavailable for {Path}", path);
            return ComputeResult<TResponse>.Fail(503, "The compute service is unavailable.");
        }
    }

    private static string CacheKey<TRequest>(string path, TRequest request)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(request, ComputeJson);
        return $"compute:{path}:{Convert.ToHexString(SHA256.HashData(json))}";
    }

    private static async Task<string> ReadDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString()!;
            }
        }
        catch (JsonException)
        {
        }

        return "The request could not be processed.";
    }
}