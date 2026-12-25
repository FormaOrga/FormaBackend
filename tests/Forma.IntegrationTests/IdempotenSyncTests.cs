using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Forma.Application.DTOs.Workout;
using Forma.Domain.Entities;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class IdempotentSyncTests
{
    private static readonly Guid BarbellBenchPressId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public IdempotentSyncTests(ApiFactory factory)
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

    private static SyncWorkoutRequest NewWorkout(Guid clientId, string notes = "First version")
    {
        var day = DateTime.UtcNow.Date.AddDays(-1);
        var start = day.AddHours(16);

        return new SyncWorkoutRequest
        {
            ClientId = clientId,
            Date = day,
            StartTime = start,
            EndTime = start.AddMinutes(60),
            Notes = notes,
            Exercises =
            {
                new SyncExerciseRequest
                {
                    ExerciseId = BarbellBenchPressId,
                    Order = 1,
                    Sets =
                    {
                        new SyncSetRequest { SetNumber = 1, Reps = 12, Weight = 40 },
                        new SyncSetRequest { SetNumber = 2, Reps = 8, Weight = 80 }
                    }
                }
            }
        };
    }

    private async Task<WorkoutResponse> SyncAsync(SyncWorkoutRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<WorkoutResponse>())!;
    }

    private async Task<(int Workouts, int Exercises, int Sets)> CountRowsAsync(Guid userId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();

        return (
            await db.Set<Workout>().CountAsync(w => w.UserId == userId),
            await db.Set<WorkoutExercise>().CountAsync(we => we.Workout.UserId == userId),
            await db.Set<Set>().CountAsync(s => s.WorkoutExercise.Workout.UserId == userId));
    }

    [Fact]
    public async Task SendingTheSameRequestTwice_CreatesOneWorkout_AndReturnsTheSameResult()
    {
        var userId = await SignInAsync();
        var request = NewWorkout(Guid.NewGuid());

        var first = await SyncAsync(request);
        var second = await SyncAsync(request);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(request.ClientId, second.ClientId);
        Assert.Equal(2, second.Exercises[0].Sets.Count);
        Assert.Equal((1, 1, 2), await CountRowsAsync(userId));   // one workout, one exercise, two sets
    }

    [Fact]
    public async Task ARetryWithTheSameClientId_ReturnsTheOriginalWorkout_NotTheNewData()
    {
        var userId = await SignInAsync();
        var clientId = Guid.NewGuid();

        var first = await SyncAsync(NewWorkout(clientId, "First version"));
        var second = await SyncAsync(NewWorkout(clientId, "Changed notes"));

        Assert.Equal(first.Id, second.Id);
        Assert.Equal("First version", second.Notes);
        Assert.Equal(1, (await CountRowsAsync(userId)).Workouts);
    }

    [Fact]
    public async Task DifferentClientIds_CreateDifferentWorkouts()
    {
        var userId = await SignInAsync();

        var first = await SyncAsync(NewWorkout(Guid.NewGuid()));
        var second = await SyncAsync(NewWorkout(Guid.NewGuid()));

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, (await CountRowsAsync(userId)).Workouts);
    }

    [Fact]
    public async Task TheSameClientId_ForTwoUsers_CreatesAWorkoutForEach()
    {
        var clientId = Guid.NewGuid();

        var firstUser = await SignInAsync();
        var first = await SyncAsync(NewWorkout(clientId));

        var secondUser = await SignInAsync();
        var second = await SyncAsync(NewWorkout(clientId));

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(1, (await CountRowsAsync(firstUser)).Workouts);
        Assert.Equal(1, (await CountRowsAsync(secondUser)).Workouts);
    }

    [Fact]
    public async Task IdenticalRequestsSentAtTheSameTime_CreateOneWorkout()
    {
        var userId = await SignInAsync();
        var request = NewWorkout(Guid.NewGuid());

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SyncAsync(request)));

        Assert.Single(results.Select(r => r.Id).Distinct());
        Assert.Equal((1, 1, 2), await CountRowsAsync(userId));
    }

    [Fact]
    public async Task AMissingClientId_Returns400()
    {
        await SignInAsync();
        var request = NewWorkout(Guid.Empty);

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
    }
}