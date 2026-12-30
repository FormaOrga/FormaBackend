using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Forma.Application.DTOs.Workout;
using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class SyncValidationApiTests
{
    private static readonly Guid BarbellBenchPressId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public SyncValidationApiTests(ApiFactory factory)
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

    // One exercise per id, in order, each with one valid set.
    private static SyncWorkoutRequest NewWorkout(params Guid[] exerciseIds)
    {
        var day = DateTime.UtcNow.Date.AddDays(-1);
        var start = day.AddHours(16);

        var request = new SyncWorkoutRequest
        {
            ClientId = Guid.NewGuid(),
            Date = day,
            StartTime = start,
            EndTime = start.AddMinutes(60)
        };

        for (var i = 0; i < exerciseIds.Length; i++)
        {
            var exercise = new SyncExerciseRequest { ExerciseId = exerciseIds[i], Order = i + 1 };
            exercise.Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 10, Weight = 50 });
            request.Exercises.Add(exercise);
        }

        return request;
    }

    private async Task AssertRejectedAsync(Guid userId, SyncWorkoutRequest request, string expectedMessage)
    {
        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
        Assert.Contains(expectedMessage, body);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(0, await db.Set<Workout>().CountAsync(w => w.UserId == userId));
    }

    [Fact]
    public async Task ADuplicateExercise_Returns400_AndSavesNothing()
    {
        var userId = await SignInAsync();

        await AssertRejectedAsync(userId, NewWorkout(BarbellBenchPressId, BarbellBenchPressId), "only once");
    }

    [Fact]
    public async Task ADuplicateExerciseOrder_Returns400_AndSavesNothing()
    {
        var userId = await SignInAsync();
        var allIds = await GetSeededExerciseIdsAsync();
        var request = NewWorkout(allIds[0], allIds[1]);
        request.Exercises[1].Order = 1;

        await AssertRejectedAsync(userId, request, "order values must be unique");
    }

    [Fact]
    public async Task ADuplicateSetNumber_Returns400_AndSavesNothing()
    {
        var userId = await SignInAsync();
        var request = NewWorkout(BarbellBenchPressId);
        request.Exercises[0].Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 8, Weight = 60 });

        await AssertRejectedAsync(userId, request, "Set numbers must be unique");
    }

    [Fact]
    public async Task AnUnreasonableWeight_Returns400_AndSavesNothing()
    {
        var userId = await SignInAsync();
        var request = NewWorkout(BarbellBenchPressId);
        request.Exercises[0].Sets[0].Weight = 5000;

        await AssertRejectedAsync(userId, request, "Weight must be between");
    }

    [Fact]
    public async Task TooManyExercises_Returns400_AndSavesNothing()
    {
        var userId = await SignInAsync();
        var ids = Enumerable.Range(0, 31).Select(_ => Guid.NewGuid()).ToArray();

        await AssertRejectedAsync(userId, NewWorkout(ids), "at most 30 exercises");
    }

    [Fact]
    public async Task AWorkoutWithManyDifferentExercises_IsSaved()
    {
        await SignInAsync();
        var allIds = await GetSeededExerciseIdsAsync();   // all 12 seeded exercises

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(allIds.ToArray()));

        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var workout = await response.Content.ReadFromJsonAsync<WorkoutResponse>();
        Assert.Equal(12, workout!.Exercises.Count);
    }

    [Fact]
    public async Task OneUnknownExerciseAmongManyKnownOnes_Returns404_AndNamesIt()
    {
        var userId = await SignInAsync();
        var unknown = Guid.NewGuid();
        var request = NewWorkout(BarbellBenchPressId, unknown);

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(unknown.ToString(), body);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(0, await db.Set<Workout>().CountAsync(w => w.UserId == userId));
    }

    [Fact]
    public async Task GetExistingIds_ReturnsOnlyTheIdsThatExist()
    {
        var seeded = await GetSeededExerciseIdsAsync();
        var unknown = Guid.NewGuid();

        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IExerciseRepository>();

        var found = await repository.GetExistingIdsAsync(seeded.Append(unknown));

        Assert.Equal(seeded.ToHashSet(), found);
        Assert.DoesNotContain(unknown, found);
    }

    private async Task<List<Guid>> GetSeededExerciseIdsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IExerciseRepository>();
        return (await repository.GetAllAsync()).Select(e => e.Id).ToList();
    }
}