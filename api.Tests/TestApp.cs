using System.Net.Http.Json;
using System.Text;
using MathForge.Api.Clients;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MathForge.Api.Tests;

public sealed class TestApp(FakeCompute compute, Dictionary<string, string?>? settings = null)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(settings ?? new Dictionary<string, string?>()));
        builder.ConfigureTestServices(services =>
            services.AddHttpClient<ComputeClient>().ConfigurePrimaryHttpMessageHandler(() => compute));
    }

    public Task<HttpResponseMessage> PostAsync(string endpoint, object body) =>
        CreateClient().PostAsJsonAsync($"/api/math/{endpoint}", body);

    public Task<HttpResponseMessage> PostJsonAsync(string endpoint, string json) =>
        CreateClient().PostAsync($"/api/math/{endpoint}", new StringContent(json, Encoding.UTF8, "application/json"));
}