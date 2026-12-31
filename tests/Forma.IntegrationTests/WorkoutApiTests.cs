using Forma.Application.DTOs.Workout;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class WorkoutApiTests
{
    private static readonly Guid BarbellBenchPressId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public WorkoutApiTests(ApiFactory factory)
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

    private static SyncWorkoutRequest NewWorkout(Guid exerciseId)
    {
        var day = DateTime.UtcNow.Date.AddDays(-1);   // yesterday, so "not in the future" passes
        var start = day.AddHours(16);

        return new SyncWorkoutRequest
        {
            ClientId = Guid.NewGuid(),
            Date = day,
            StartTime = start,
            EndTime = start.AddMinutes(70),
            Notes = "Integration test workout",
            Exercises =
            {
                new SyncExerciseRequest
                {
                    ExerciseId = exerciseId,
                    Order = 1,
                    Sets =
                    {
                        new SyncSetRequest { SetNumber = 1, Reps = 12, Weight = 40, SetType = SetType.WarmUp },
                        new SyncSetRequest { SetNumber = 2, Reps = 8, Weight = 80, SetType = SetType.Normal, RPE = 8.5 }
                    }
                }
            }
        };
    }

    [Fact]
    public async Task Sync_WithoutToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(BarbellBenchPressId));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Sync_WithAValidWorkout_Returns200AndTheWorkoutDetails()
    {
        await SignInAsync();

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(BarbellBenchPressId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<WorkoutResponse>();
        Assert.NotNull(body);
        Assert.Equal("Barbell Bench Press", body.Exercises[0].ExerciseName);
        Assert.Equal(2, body.Exercises[0].Sets.Count);
        Assert.Equal(70.0, Convert.ToDouble(body.DurationMinutes));
    }

    [Fact]
    public async Task Sync_SavesTheWorkoutForTheLoggedInUser()
    {
        var userId = await SignInAsync();

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(BarbellBenchPressId));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        var workouts = await db.Set<Workout>()
            .Include(w => w.WorkoutExercises).ThenInclude(we => we.Sets)
            .Where(w => w.UserId == userId)
            .ToListAsync();

        var workout = Assert.Single(workouts);
        var exercise = Assert.Single(workout.WorkoutExercises);
        Assert.Equal(BarbellBenchPressId, exercise.ExerciseId);
        Assert.Equal(2, exercise.Sets.Count);
    }

    [Fact]
    public async Task Sync_WithAnUnknownExercise_Returns404_AndSavesNothing()
    {
        var userId = await SignInAsync();

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        var count = await db.Set<Workout>().CountAsync(w => w.UserId == userId);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task Sync_WithZeroReps_Returns400()
    {
        await SignInAsync();
        var request = NewWorkout(BarbellBenchPressId);
        request.Exercises[0].Sets[0].Reps = 0;

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ReturnsTheWorkout_ForItsOwner()
    {
        await SignInAsync();
        var createResponse = await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(BarbellBenchPressId));
        Assert.True(createResponse.IsSuccessStatusCode, await createResponse.Content.ReadAsStringAsync());
        var created = await createResponse.Content.ReadFromJsonAsync<WorkoutResponse>();

        var path = $"/api/workouts/{created!.Id}";
        var response = await _client.GetAsync(path);

        Assert.True(response.StatusCode == HttpStatusCode.OK,
            $"GET {path} returned {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var body = await response.Content.ReadFromJsonAsync<WorkoutResponse>();
        Assert.Equal(created.Id, body!.Id);
    }

    [Fact]
    public async Task GetById_WithAnUnknownId_Returns404AsProblemDetails()
    {
        await SignInAsync();

        var response = await _client.GetAsync($"/api/workouts/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
    }

    [Fact]
    public async Task GetById_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync($"/api/workouts/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ForAnotherUsersWorkout_Returns404()
    {
        await SignInAsync();   // the owner
        var created = await (await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(BarbellBenchPressId)))
            .Content.ReadFromJsonAsync<WorkoutResponse>();

        await SignInAsync();   // a stranger takes over the client

        var response = await _client.GetAsync($"/api/workouts/{created!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // The test from the work item: both cases must look the same to the caller.
    [Fact]
    public async Task GetById_ForAnotherUsersWorkout_LooksIdenticalToAMissingWorkout()
    {
        await SignInAsync();   // the owner
        var created = await (await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(BarbellBenchPressId)))
            .Content.ReadFromJsonAsync<WorkoutResponse>();

        await SignInAsync();   // a stranger takes over the client

        var anotherUsersWorkout = await _client.GetAsync($"/api/workouts/{created!.Id}");
        var missingWorkout = await _client.GetAsync($"/api/workouts/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, missingWorkout.StatusCode);
        Assert.Equal(await DescribeAsync(missingWorkout), await DescribeAsync(anotherUsersWorkout));
    }

    [Fact]
    public async Task GetById_TheOwnerStillGetsTheirWorkout_AfterAStrangerTriedToRead()
    {
        await SignInAsync();   // the owner
        var created = await (await _client.PostAsJsonAsync("/api/workouts/sync", NewWorkout(BarbellBenchPressId)))
            .Content.ReadFromJsonAsync<WorkoutResponse>();
        var ownerToken = _client.DefaultRequestHeaders.Authorization;

        await SignInAsync();   // a stranger tries and fails
        await _client.GetAsync($"/api/workouts/{created!.Id}");

        _client.DefaultRequestHeaders.Authorization = ownerToken;
        var response = await _client.GetAsync($"/api/workouts/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Everything in the response except the trace id, which is different on every request by design.
    private static async Task<Dictionary<string, string>> DescribeAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var fields = doc.RootElement.EnumerateObject()
            .Where(property => property.Name != "traceId")
            .ToDictionary(property => property.Name, property => property.Value.GetRawText());

        fields["httpStatus"] = ((int)response.StatusCode).ToString();
        fields["contentType"] = response.Content.Headers.ContentType?.ToString() ?? "";
        return fields;
    }

    [Fact]
    public async Task SeededExercises_KeepTheirFixedIds()
    {
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IExerciseRepository>();

        var exercise = await repo.GetByIdAsync(BarbellBenchPressId);

        Assert.NotNull(exercise);
        Assert.Equal("Barbell Bench Press", exercise.Name);
    }
}