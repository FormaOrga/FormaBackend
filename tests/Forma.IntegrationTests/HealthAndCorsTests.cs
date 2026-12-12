using System.Net;
using Forma.Api.Health;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class HealthAndCorsTests
{
    private const string AllowedOrigin = "https://app.example.com";

    private readonly HttpClient _client;

    public HealthAndCorsTests(ApiFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    // ---------- Health ----------

    [Fact]
    public async Task Health_Returns200Healthy_WhenTheDatabaseIsReachable()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task HealthCheck_IsUnhealthy_WhenTheDatabaseCannotBeReached()
    {
        // Nothing listens on port 1, so the connection is refused straight away.
        var options = new DbContextOptionsBuilder<FormaDbContext>()
            .UseNpgsql("Host=localhost;Port=1;Database=none;Username=none;Password=none;Timeout=2")
            .Options;
        await using var db = new FormaDbContext(options);

        var result = await new DatabaseHealthCheck(db).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    // ---------- CORS ----------

    private async Task<HttpResponseMessage> PreflightAsync(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return await _client.SendAsync(request);
    }

    [Fact]
    public async Task Cors_AllowsAConfiguredOrigin()
    {
        var response = await PreflightAsync(AllowedOrigin);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        Assert.Equal(AllowedOrigin, values!.Single());
    }

    [Fact]
    public async Task Cors_DoesNotAllowAnUnknownOrigin()
    {
        var response = await PreflightAsync("https://evil.example.com");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}