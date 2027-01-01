using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Forma.Application.DTOs.Exercise;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ExerciseApiTests
{
    private static readonly Guid BarbellBenchPressId = Guid.Parse("e283a456-dd15-479d-a680-28edc98e168c");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ExerciseApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    private async Task SignInAsync()
    {
        var auth = await AuthApi.RegisterAsync(_factory, _client, AuthApi.NewEmail());
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
    }

    [Fact]
    public async Task GetExercises_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/exercises");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetExercises_ReturnsTheSeededExercisesWithTheirMuscles()
    {
        await SignInAsync();

        var response = await _client.GetAsync("/api/exercises");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var exercises = await response.Content.ReadFromJsonAsync<List<ExerciseResponse>>();
        Assert.Equal(62, exercises!.Count);

        var benchPress = Assert.Single(exercises, e => e.Id == BarbellBenchPressId);
        Assert.Equal("Barbell Bench Press", benchPress.Name);
        Assert.Equal(4, benchPress.Muscles.Count);
        Assert.Equal(100.0, benchPress.Muscles.Sum(m => m.PercentageContribution));
    }

    [Fact]
    public async Task GetExercises_FiltersByMuscle()
    {
        await SignInAsync();

        var response = await _client.GetAsync("/api/exercises?muscle=LateralHeadTriceps");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var exercises = await response.Content.ReadFromJsonAsync<List<ExerciseResponse>>();
        Assert.NotEmpty(exercises!);
        var all = await _client.GetFromJsonAsync<List<ExerciseResponse>>("/api/exercises");
        Assert.True(exercises!.Count < all!.Count, "The chest flies do not work the triceps, so they must be left out.");
        Assert.All(exercises, e => Assert.Contains(e.Muscles, m => m.MuscleName == "LateralHeadTriceps"));
    }

    [Theory]
    [InlineData("banana")]
    [InlineData("999")]
    public async Task GetExercises_WithAnInvalidMuscle_Returns400AsProblemDetails(string muscle)
    {
        await SignInAsync();

        var response = await _client.GetAsync($"/api/exercises?muscle={muscle}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task EverySeededExercise_HasMusclePercentagesThatAddUpTo100()
    {
        await SignInAsync();

        var exercises = await _client.GetFromJsonAsync<List<ExerciseResponse>>("/api/exercises");

        Assert.NotEmpty(exercises!);
        Assert.All(exercises!, e =>
        {
            var total = e.Muscles.Sum(m => m.PercentageContribution);
            Assert.True(total == 100, $"{e.Name} adds up to {total}, not 100.");
        });
    }
}