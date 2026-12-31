using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Forma.Application.DTOs.Workout;
using Forma.Domain.Entities;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class WorkoutUpdateApiTests
{
    private static readonly Guid BarbellBenchPressId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c");
    private static readonly Guid DumbbellBenchPressId = Guid.Parse("5f90288a-a8e3-4e2f-a58c-068bd9c8ad07");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public WorkoutUpdateApiTests(ApiFactory factory)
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

    // The original workout: one exercise, two sets, notes "Original".
    private static SyncWorkoutRequest NewOriginal()
    {
        var day = DateTime.UtcNow.Date.AddDays(-2);
        var start = day.AddHours(16);

        var request = new SyncWorkoutRequest
        {
            ClientId = Guid.NewGuid(),
            Date = day,
            StartTime = start,
            EndTime = start.AddMinutes(60),
            Notes = "Original"
        };
        var exercise = new SyncExerciseRequest { ExerciseId = BarbellBenchPressId, Order = 1 };
        exercise.Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 12, Weight = 40 });
        exercise.Sets.Add(new SyncSetRequest { SetNumber = 2, Reps = 8, Weight = 80 });
        request.Exercises.Add(exercise);
        return request;
    }

    // The replacement: a 90-minute workout with the given exercises, three sets each.
    private static UpdateWorkoutRequest NewUpdate(params Guid[] exerciseIds)
    {
        var day = DateTime.UtcNow.Date.AddDays(-1);
        var start = day.AddHours(9);

        var request = new UpdateWorkoutRequest
        {
            Date = day,
            StartTime = start,
            EndTime = start.AddMinutes(90),
            Notes = "Updated notes"
        };

        for (var i = 0; i < exerciseIds.Length; i++)
        {
            var exercise = new SyncExerciseRequest { ExerciseId = exerciseIds[i], Order = i + 1 };
            for (var n = 1; n <= 3; n++)
                exercise.Sets.Add(new SyncSetRequest { SetNumber = n, Reps = 5, Weight = 100 });
            request.Exercises.Add(exercise);
        }

        return request;
    }

    private async Task<WorkoutResponse> CreateAsync(SyncWorkoutRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<WorkoutResponse>())!;
    }

    private async Task<WorkoutResponse> GetAsync(Guid id)
    {
        var response = await _client.GetAsync($"/api/workouts/{id}");
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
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

    // Everything in the response except the trace id, which differs on every request by design.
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
    public async Task Put_ChangesTheStoredData_ForTheOwner()
    {
        var userId = await SignInAsync();
        var original = await CreateAsync(NewOriginal());

        var response = await _client.PutAsJsonAsync(
            $"/api/workouts/{original.Id}", NewUpdate(DumbbellBenchPressId, BarbellBenchPressId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<WorkoutResponse>();
        Assert.Equal(original.Id, updated!.Id);
        Assert.Equal(original.ClientId, updated.ClientId);          // the client id never changes
        Assert.Equal("Updated notes", updated.Notes);
        Assert.Equal(90.0, Convert.ToDouble(updated.DurationMinutes));
        Assert.Equal(new[] { DumbbellBenchPressId, BarbellBenchPressId }, updated.Exercises.Select(e => e.ExerciseId));
        Assert.All(updated.Exercises, e => Assert.Equal(3, e.Sets.Count));

        // Reading it again gives the new data.
        var read = await GetAsync(original.Id);
        Assert.Equal("Updated notes", read.Notes);
        Assert.Equal(2, read.Exercises.Count);

        // The old exercise and set rows are gone: 1 workout, 2 exercises, 6 sets (and not 3 and 8).
        Assert.Equal((1, 2, 6), await CountRowsAsync(userId));
    }

    [Fact]
    public async Task Put_ByAnotherUser_Returns404_AndLeavesTheWorkoutUnchanged()
    {
        await SignInAsync();   // the owner
        var original = await CreateAsync(NewOriginal());
        var ownerToken = _client.DefaultRequestHeaders.Authorization;

        await SignInAsync();   // a stranger takes over the client
        var response = await _client.PutAsJsonAsync($"/api/workouts/{original.Id}", NewUpdate(DumbbellBenchPressId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        _client.DefaultRequestHeaders.Authorization = ownerToken;
        var stored = await GetAsync(original.Id);
        Assert.Equal("Original", stored.Notes);
        Assert.Equal(BarbellBenchPressId, Assert.Single(stored.Exercises).ExerciseId);
        Assert.Equal(2, stored.Exercises[0].Sets.Count);
    }

    [Fact]
    public async Task Put_ForAnotherUsersWorkout_LooksIdenticalToAMissingWorkout()
    {
        await SignInAsync();   // the owner
        var original = await CreateAsync(NewOriginal());

        await SignInAsync();   // a stranger takes over the client
        var anotherUsersWorkout = await _client.PutAsJsonAsync($"/api/workouts/{original.Id}", NewUpdate(DumbbellBenchPressId));
        var missingWorkout = await _client.PutAsJsonAsync($"/api/workouts/{Guid.NewGuid()}", NewUpdate(DumbbellBenchPressId));

        Assert.Equal(HttpStatusCode.NotFound, missingWorkout.StatusCode);
        Assert.Equal(await DescribeAsync(missingWorkout), await DescribeAsync(anotherUsersWorkout));
    }

    [Fact]
    public async Task Put_WithoutToken_Returns401()
    {
        var response = await _client.PutAsJsonAsync($"/api/workouts/{Guid.NewGuid()}", NewUpdate(BarbellBenchPressId));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Put_WithAnInvalidBody_Returns400_AndLeavesTheWorkoutUnchanged()
    {
        await SignInAsync();
        var original = await CreateAsync(NewOriginal());

        // The same exercise twice breaks the same rule as when creating a workout.
        var response = await _client.PutAsJsonAsync(
            $"/api/workouts/{original.Id}", NewUpdate(BarbellBenchPressId, BarbellBenchPressId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
        Assert.Contains("only once", await response.Content.ReadAsStringAsync());
        Assert.Equal("Original", (await GetAsync(original.Id)).Notes);
    }

    [Fact]
    public async Task Put_WithAnUnknownExercise_Returns404_AndLeavesTheWorkoutUnchanged()
    {
        var userId = await SignInAsync();
        var original = await CreateAsync(NewOriginal());
        var unknown = Guid.NewGuid();

        var response = await _client.PutAsJsonAsync($"/api/workouts/{original.Id}", NewUpdate(unknown));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(unknown.ToString(), await response.Content.ReadAsStringAsync());

        var stored = await GetAsync(original.Id);
        Assert.Equal("Original", stored.Notes);
        Assert.Equal(2, stored.Exercises[0].Sets.Count);
        Assert.Equal((1, 1, 2), await CountRowsAsync(userId));
    }

    [Fact]
    public async Task ARetriedSync_AfterAnUpdate_ReturnsTheUpdatedWorkout_AndCreatesNothingNew()
    {
        var userId = await SignInAsync();
        var originalRequest = NewOriginal();
        var original = await CreateAsync(originalRequest);

        (await _client.PutAsJsonAsync($"/api/workouts/{original.Id}", NewUpdate(DumbbellBenchPressId)))
            .EnsureSuccessStatusCode();

        // A late retry of the very first request: the client id is still taken, so the stored (updated) workout comes back.
        var retry = await CreateAsync(originalRequest);

        Assert.Equal(original.Id, retry.Id);
        Assert.Equal("Updated notes", retry.Notes);
        Assert.Equal(1, (await CountRowsAsync(userId)).Workouts);
    }
}