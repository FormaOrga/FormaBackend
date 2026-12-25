using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Forma.Application.DTOs.Workout;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class WorkoutListApiTests
{
    private static readonly Guid BarbellBenchPressId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public WorkoutListApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    // Registers a new user and switches the client to that user's token.
    private async Task SignInAsync()
    {
        var auth = await AuthApi.RegisterAsync(_factory, _client, AuthApi.NewEmail());
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
    }

    private async Task<Guid> CreateWorkoutAsync(int daysAgo, int setCount)
    {
        var date = DateTime.UtcNow.Date.AddDays(-daysAgo);
        var start = date.AddHours(16);

        var request = new SyncWorkoutRequest
        {
            ClientId = Guid.NewGuid(),
            Date = date,
            StartTime = start,
            EndTime = start.AddMinutes(60),
            Exercises =
            {
                new SyncExerciseRequest
                {
                    ExerciseId = BarbellBenchPressId,
                    Order = 1,
                    Sets = Enumerable.Range(1, setCount)
                        .Select(n => new SyncSetRequest { SetNumber = n, Reps = 10, Weight = 50 })
                        .ToList()
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/api/workouts/sync", request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<WorkoutResponse>())!.Id;
    }

    private async Task<WorkoutListResponse> GetListAsync(string query = "")
    {
        var response = await _client.GetAsync("/api/workouts" + query);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<WorkoutListResponse>())!;
    }

    [Fact]
    public async Task GetWorkouts_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/workouts");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetWorkouts_ForAUserWithNoWorkouts_ReturnsAnEmptyList()
    {
        await SignInAsync();

        var list = await GetListAsync();

        Assert.Empty(list.Workouts);
        Assert.Equal(0, list.TotalCount);
        Assert.Equal(0, list.TotalPages);
        Assert.Equal(1, list.Page);
        Assert.Equal(20, list.PageSize);   // the defaults
    }

    [Fact]
    public async Task GetWorkouts_ReturnsNewestFirst_WithExerciseAndSetCounts()
    {
        await SignInAsync();
        var oldest = await CreateWorkoutAsync(daysAgo: 3, setCount: 2);
        var newest = await CreateWorkoutAsync(daysAgo: 1, setCount: 3);
        var middle = await CreateWorkoutAsync(daysAgo: 2, setCount: 1);

        var list = await GetListAsync();

        Assert.Equal(new[] { newest, middle, oldest }, list.Workouts.Select(w => w.Id));
        Assert.Equal(new[] { 3, 1, 2 }, list.Workouts.Select(w => w.TotalSets));
        Assert.All(list.Workouts, w => Assert.Equal(1, w.TotalExercises));
        Assert.All(list.Workouts, w => Assert.Equal(60.0, Convert.ToDouble(w.DurationMinutes)));
    }

    [Fact]
    public async Task GetWorkouts_PagesThroughTheResults_WithoutRepeatsOrGaps()
    {
        await SignInAsync();
        var ids = new List<Guid>();
        for (var daysAgo = 1; daysAgo <= 5; daysAgo++)   // 1 day ago is the newest
            ids.Add(await CreateWorkoutAsync(daysAgo, setCount: 1));

        var page1 = await GetListAsync("?page=1&pageSize=2");
        var page2 = await GetListAsync("?page=2&pageSize=2");
        var page3 = await GetListAsync("?page=3&pageSize=2");
        var page4 = await GetListAsync("?page=4&pageSize=2");

        Assert.Equal(5, page1.TotalCount);
        Assert.Equal(3, page1.TotalPages);
        Assert.Equal(2, page1.Workouts.Count);
        Assert.Equal(2, page2.Workouts.Count);
        Assert.Single(page3.Workouts);
        Assert.Empty(page4.Workouts);
        Assert.Equal(
            ids,
            page1.Workouts.Concat(page2.Workouts).Concat(page3.Workouts).Select(w => w.Id));
    }

    [Fact]
    public async Task GetWorkouts_SendsTotalPagesInTheJson()
    {
        await SignInAsync();
        for (var daysAgo = 1; daysAgo <= 3; daysAgo++)
            await CreateWorkoutAsync(daysAgo, setCount: 1);

        var response = await _client.GetAsync("/api/workouts?page=1&pageSize=2");
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(3, doc.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, doc.RootElement.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    public async Task GetWorkouts_DoesNotIncludeOtherUsersWorkouts()
    {
        await SignInAsync();   // the first user creates two workouts
        await CreateWorkoutAsync(daysAgo: 1, setCount: 1);
        await CreateWorkoutAsync(daysAgo: 2, setCount: 1);

        await SignInAsync();   // a second user takes over the client

        var before = await GetListAsync();
        await CreateWorkoutAsync(daysAgo: 1, setCount: 1);
        var after = await GetListAsync();

        Assert.Equal(0, before.TotalCount);
        Assert.Equal(1, after.TotalCount);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=51")]
    [InlineData("page=abc")]
    [InlineData("pageSize=abc")]
    public async Task GetWorkouts_WithInvalidPaging_Returns400AsProblemDetails(string query)
    {
        await SignInAsync();

        var response = await _client.GetAsync("/api/workouts?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
    }
}