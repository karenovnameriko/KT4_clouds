using Microsoft.AspNetCore.Mvc.Testing;

namespace Kt3Demo.Tests;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("Healthy", content);
    }

    [Fact]
    public async Task Info_ReturnsApplicationName()
    {
        var response = await _client.GetAsync("/api/info");

        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("KT3 Demo API", content);
        Assert.Contains("1.0.0", content);
    }
}
