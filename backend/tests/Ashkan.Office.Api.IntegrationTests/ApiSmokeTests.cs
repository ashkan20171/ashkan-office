using System.Net;
using Xunit;

namespace Ashkan.Office.Api.IntegrationTests;

public sealed class ApiSmokeTests(OfficeApiFactory factory) : IClassFixture<OfficeApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_ReturnsHealthy_WhenDatabaseIsAvailable()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Healthy", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Connected", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Ready_ReturnsNotConfigured_WhenNoEfMigrationsExist()
    {
        var response = await _client.GetAsync("/ready");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("NotConfigured", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Me_RejectsAnonymousRequest()
    {
        var response = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_RejectsInvalidCredentials()
    {
        using var content = new StringContent("{\"email\":\"missing@example.test\",\"password\":\"WrongPassword123!\"}", System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/auth/login", content);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
