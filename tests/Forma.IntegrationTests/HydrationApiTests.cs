using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Forma.Application.DTOs.Hydration;
using Forma.Application.DTOs.Workout;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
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

    [Fact]
    public async Task GetToday_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/hydration/today");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetToday_LoggingWaterChangesConsumedAndRemaining()
    {
        await SignInAsync(); // registered with weight 80 kg -> 2800 ml target

        var before = await _client.GetFromJsonAsync<HydrationTodayResponse>("/api/hydration/today");
        Assert.NotNull(before);
        Assert.Equal(2800, before.TargetMl);
        Assert.Equal(0, before.ConsumedMl);
        Assert.Equal(2800, before.RemainingMl);

        Assert.True((await _client.PostAsJsonAsync("/api/hydration", ValidRequest(250))).IsSuccessStatusCode);
        Assert.True((await _client.PostAsJsonAsync("/api/hydration", ValidRequest(350))).IsSuccessStatusCode);

        var after = await _client.GetFromJsonAsync<HydrationTodayResponse>("/api/hydration/today");
        Assert.NotNull(after);
        Assert.Equal(2800, after.TargetMl);
        Assert.Equal(600, after.ConsumedMl);
        Assert.Equal(2200, after.RemainingMl);
    }

    [Fact]
    public async Task GetToday_CountsOnlyTheLoggedInUsersEntries()
    {
        var firstUserId = await SignInAsync();
        Assert.True((await _client.PostAsJsonAsync("/api/hydration", ValidRequest(250))).IsSuccessStatusCode);
        var firstUserAuth = _client.DefaultRequestHeaders.Authorization;

        await SignInAsync();
        Assert.True((await _client.PostAsJsonAsync("/api/hydration", ValidRequest(750))).IsSuccessStatusCode);
        var secondUserSummary = await _client.GetFromJsonAsync<HydrationTodayResponse>("/api/hydration/today");
        Assert.Equal(750, secondUserSummary!.ConsumedMl);
        Assert.Equal(2050, secondUserSummary.RemainingMl);

        _client.DefaultRequestHeaders.Authorization = firstUserAuth;
        var firstUserSummary = await _client.GetFromJsonAsync<HydrationTodayResponse>("/api/hydration/today");
        Assert.Equal(250, firstUserSummary!.ConsumedMl);
        Assert.Equal(2550, firstUserSummary.RemainingMl);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(1, await db.Set<WaterIntake>().CountAsync(w => w.UserId == firstUserId));
    }

    [Fact]
    public async Task GetToday_DoesNotCountEntriesFromPreviousDays()
    {
        await SignInAsync();
        var yesterday = ValidRequest(500);
        yesterday.LoggedAt = DateTime.UtcNow.Date.AddDays(-1).AddHours(12);

        Assert.True((await _client.PostAsJsonAsync("/api/hydration", yesterday)).IsSuccessStatusCode);

        var summary = await _client.GetFromJsonAsync<HydrationTodayResponse>("/api/hydration/today");
        Assert.Equal(0, summary!.ConsumedMl);
        Assert.Equal(2800, summary.RemainingMl);
    }

    [Fact]
    public async Task GetToday_AddsTodaysWorkoutHoursToTheTarget()
    {
        await SignInAsync();
        var today = DateTime.UtcNow.Date;
        var start = today.AddHours(16);
        var workout = new SyncWorkoutRequest
        {
            ClientId = Guid.NewGuid(),
            Date = today,
            StartTime = start,
            EndTime = start.AddMinutes(90),
            Exercises =
            {
                new SyncExerciseRequest
                {
                    ExerciseId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c"),
                    Order = 1,
                    Sets = { new SyncSetRequest { SetNumber = 1, Reps = 10, Weight = 50 } }
                }
            }
        };
        var sync = await _client.PostAsJsonAsync("/api/workouts/sync", workout);
        Assert.True(sync.IsSuccessStatusCode, await sync.Content.ReadAsStringAsync());

        Assert.True((await _client.PostAsJsonAsync("/api/hydration", ValidRequest(250))).IsSuccessStatusCode);

        var summary = await _client.GetFromJsonAsync<HydrationTodayResponse>("/api/hydration/today");
        Assert.NotNull(summary);
        Assert.Equal(3550, summary.TargetMl); // 80*35 + 1.5h*500
        Assert.Equal(250, summary.ConsumedMl);
        Assert.Equal(3300, summary.RemainingMl);
    }

    [Fact]
    public async Task GetToday_ClampsRemainingToZero_WhenMoreThanTheTargetWasConsumed()
    {
        await SignInAsync();
        Assert.True((await _client.PostAsJsonAsync("/api/hydration", ValidRequest(1000))).IsSuccessStatusCode);
        Assert.True((await _client.PostAsJsonAsync("/api/hydration", ValidRequest(2000))).IsSuccessStatusCode);

        var summary = await _client.GetFromJsonAsync<HydrationTodayResponse>("/api/hydration/today");
        Assert.Equal(2800, summary!.TargetMl);
        Assert.Equal(3000, summary.ConsumedMl);
        Assert.Equal(0, summary.RemainingMl);
    }
}
