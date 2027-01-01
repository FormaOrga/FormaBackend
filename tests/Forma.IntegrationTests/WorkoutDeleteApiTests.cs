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
public class WorkoutDeleteApiTests
{
    private static readonly Guid BarbellBenchPressId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public WorkoutDeleteApiTests(ApiFactory factory)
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

    // One exercise with two sets.
    private static SyncWorkoutRequest NewWorkout()
    {
        var day = DateTime.UtcNow.Date.AddDays(-1);
        var start = day.AddHours(16);

        var request = new SyncWorkoutRequest
        {
            ClientId = Guid.NewGuid(),
            Date = day,
            StartTime = start,
            EndTime = start.AddMinutes(60),
            Notes = "To be deleted"
        };
        var exercise = new SyncExerciseRequest { ExerciseId = BarbellBenchPressId, Order = 1 };
        exercise.Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 12, Weight = 40 });
        exercise.Sets.Add(new SyncSetRequest { SetNumber = 2, Reps = 8, Weight = 80 });
        request.Exercises.Add(exercise);
        return request;
    }

    private async Task<WorkoutResponse> CreateAsync(SyncWorkoutRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);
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
    public async Task Delete_RemovesTheWorkoutAndItsChildren_ButNothingElse()
    {
        var userId = await SignInAsync();
        var doomed = await CreateAsync(NewWorkout());
        var kept = await CreateAsync(NewWorkout());
        Assert.Equal((2, 2, 4), await CountRowsAsync(userId));

        var response = await _client.DeleteAsync($"/api/workouts/{doomed.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());

        // The workout, its exercise and its two sets are gone. The other workout is intact.
        Assert.Equal((1, 1, 2), await CountRowsAsync(userId));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/workouts/{doomed.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/workouts/{kept.Id}")).StatusCode);

        var list = await (await _client.GetAsync("/api/workouts")).Content.ReadFromJsonAsync<WorkoutListResponse>();
        Assert.Equal(1, list!.TotalCount);
        Assert.Equal(kept.Id, Assert.Single(list.Workouts).Id);

        // The exercise catalog is not touched by the cascade.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(62, await db.Set<Exercise>().CountAsync());
    }

    [Fact]
    public async Task Delete_ByAnotherUser_Returns404_AndKeepsTheWorkout()
    {
        var ownerId = await SignInAsync();
        var workout = await CreateAsync(NewWorkout());
        var ownerToken = _client.DefaultRequestHeaders.Authorization;

        await SignInAsync();   // a stranger takes over the client
        var response = await _client.DeleteAsync($"/api/workouts/{workout.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        _client.DefaultRequestHeaders.Authorization = ownerToken;
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/workouts/{workout.Id}")).StatusCode);
        Assert.Equal((1, 1, 2), await CountRowsAsync(ownerId));
    }

    [Fact]
    public async Task Delete_ForAnotherUsersWorkout_LooksIdenticalToAMissingWorkout()
    {
        await SignInAsync();   // the owner
        var workout = await CreateAsync(NewWorkout());

        await SignInAsync();   // a stranger takes over the client
        var anotherUsersWorkout = await _client.DeleteAsync($"/api/workouts/{workout.Id}");
        var missingWorkout = await _client.DeleteAsync($"/api/workouts/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, missingWorkout.StatusCode);
        Assert.Equal(await DescribeAsync(missingWorkout), await DescribeAsync(anotherUsersWorkout));
    }

    [Fact]
    public async Task Delete_WithoutToken_Returns401()
    {
        var response = await _client.DeleteAsync($"/api/workouts/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Delete_TwoTimes_Returns204ThenA404()
    {
        await SignInAsync();
        var workout = await CreateAsync(NewWorkout());

        var first = await _client.DeleteAsync($"/api/workouts/{workout.Id}");
        var second = await _client.DeleteAsync($"/api/workouts/{workout.Id}");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    [Fact]
    public async Task Delete_SentAtTheSameTime_NeverCausesAServerError()
    {
        await SignInAsync();
        var workout = await CreateAsync(NewWorkout());

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => _client.DeleteAsync($"/api/workouts/{workout.Id}")));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.NotFound));
    }

    // Records current behavior: after a delete the client id is free again, so a late retry of
    // the original create request makes the workout again. The app must drop pending syncs when the user deletes.
    [Fact]
    public async Task ALateRetryOfTheCreateRequest_AfterADelete_CreatesANewWorkout()
    {
        var userId = await SignInAsync();
        var request = NewWorkout();
        var original = await CreateAsync(request);
        (await _client.DeleteAsync($"/api/workouts/{original.Id}")).EnsureSuccessStatusCode();

        var retry = await CreateAsync(request);

        Assert.NotEqual(original.Id, retry.Id);
        Assert.Equal(1, (await CountRowsAsync(userId)).Workouts);
    }
}