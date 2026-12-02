using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Text.Json;

namespace MathForge.Client.Services;

public sealed record MathResult(string InputLatex, string Result, string ResultLatex);

public sealed record MathResponse(MathResult? Value, IReadOnlyList<string> Errors)
{
    public bool IsSuccess => Value is not null;

    public static MathResponse Ok(MathResult value) => new(value, []);

    public static MathResponse Fail(params string[] errors) => new(null, errors);
}

public sealed class MathApi(HttpClient http)
{
    public async Task<MathResponse> SolveAsync(string endpoint, object request)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync($"api/math/{endpoint}", request);
        }
        catch (HttpRequestException)
        {
            return MathResponse.Fail("Can't reach MathForge right now. Check your connection and try again.");
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<MathResult>();
                return result is not null
                    ? MathResponse.Ok(result)
                    : MathResponse.Fail("The server returned an empty result.");
            }

            return MathResponse.Fail([.. await ReadErrorsAsync(response)]);
        }
    }

    private static async Task<List<string>> ReadErrorsAsync(HttpResponseMessage response)
    {
        try
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                return errors.EnumerateObject()
                    .SelectMany(field => field.Value.EnumerateArray())
                    .Select(message => message.GetString() ?? "")
                    .Where(message => message.Length > 0)
                    .Distinct()
                    .ToList();
            }

            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return [detail.GetString()!];
            }
        }
        catch (JsonException)
        {
        }

        return [$"Something went wrong (error {(int)response.StatusCode}). Please try again."];
    }
}