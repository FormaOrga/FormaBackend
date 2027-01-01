using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Forma.Application.DTOs.Hydration;
using Forma.Domain.Entities;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class HydrationApiTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public HydrationApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    private async Task<Guid> SignInAsync()
    {
        var auth = await AuthApi.RegisterAsync(_factory, _client, AuthApi.NewEmail());
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return auth.UserId;
    }

    private static LogWaterIntakeRequest ValidRequest(double amountMl = 250)
    {
        var loggedAt = DateTime.UtcNow.AddMinutes(-10);
        // PostgreSQL timestamps have microsecond precision, so use whole seconds for exact round-trip checks.
        loggedAt = loggedAt.AddTicks(-(loggedAt.Ticks % TimeSpan.TicksPerSecond));

        return new LogWaterIntakeRequest
        {
            AmountMl = amountMl,
            LoggedAt = loggedAt
        };
    }

    [Fact]
    public async Task Log_WithoutToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/hydration", ValidRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Log_WithAValidRequest_Returns200AndSavesForTheLoggedInUser()
    {
        var userId = await SignInAsync();
        var request = ValidRequest(amountMl: 350);

        var response = await _client.PostAsJsonAsync("/api/hydration", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<WaterIntakeResponse>();
        Assert.NotNull(body);
        Assert.Equal(userId, body.UserId);
        Assert.Equal(350, body.AmountMl);
        Assert.Equal(request.LoggedAt, body.LoggedAt);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        var intake = Assert.Single(await db.Set<WaterIntake>().Where(w => w.UserId == userId).ToListAsync());
        Assert.Equal(350, intake.AmountMl);
        Assert.Equal(request.LoggedAt, intake.LoggedAt);
    }

    [Fact]
    public async Task Log_TakesTheUserIdFromTheToken_EvenWhenTheBodyContainsAnotherUserId()
    {
        var userId = await SignInAsync();
        var request = ValidRequest();
        var bodyWithForeignUserId = new
        {
            request.AmountMl,
            request.LoggedAt,
            userId = Guid.NewGuid()
        };

        var response = await _client.PostAsJsonAsync("/api/hydration", bodyWithForeignUserId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<WaterIntakeResponse>();
        Assert.Equal(userId, created!.UserId);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        var intake = Assert.Single(await db.Set<WaterIntake>().Where(w => w.UserId == userId).ToListAsync());
        Assert.Equal(userId, intake.UserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-250)]
    [InlineData(2001)]
    [InlineData(100000)]
    public async Task Log_WithAnInvalidAmount_Returns400AndSavesNothing(double amountMl)
    {
        var userId = await SignInAsync();

        var response = await _client.PostAsJsonAsync("/api/hydration", ValidRequest(amountMl));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(0, await db.Set<WaterIntake>().CountAsync(w => w.UserId == userId));
    }

    [Fact]
    public async Task Log_WithAFutureTime_Returns400AndSavesNothing()
    {
        var userId = await SignInAsync();
        var request = ValidRequest();
        request.LoggedAt = DateTime.UtcNow.AddHours(1);

        var response = await _client.PostAsJsonAsync("/api/hydration", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(0, await db.Set<WaterIntake>().CountAsync(w => w.UserId == userId));
    }
}
