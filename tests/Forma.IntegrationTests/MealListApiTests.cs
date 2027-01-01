using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Forma.Application.DTOs.Meal;
using Forma.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class MealListApiTests
{
    private static readonly Guid ChickenId = Guid.Parse("5b766ef3-97c6-54ab-9585-8ab8cc5655c5");
    private static readonly Guid RiceId = Guid.Parse("bc8deed0-5256-5ea6-bc39-a1005d019236");

    // All test dates are in the past so the create-meal validator accepts them.
    private static readonly DateTime TargetDay = DateTime.UtcNow.Date.AddDays(-3);

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public MealListApiTests(ApiFactory factory)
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

    private async Task<MealResponse> CreateMealAsync(DateTime loggedAt, MealType type = MealType.Lunch, double grams = 200)
    {
        var request = new CreateMealRequest
        {
            Type = type,
            LoggedAt = loggedAt,
            Foods =
            {
                new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = grams },
                new CreateMealFoodRequest { FoodItemId = RiceId, QuantityGrams = grams + 50 }
            }
        };

        var response = await _client.PostAsJsonAsync("/api/meals", request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<MealResponse>())!;
    }

    private async Task<List<MealResponse>> GetMealsAsync(string? dateQuery = null)
    {
        var response = await _client.GetAsync("/api/meals" + dateQuery);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<List<MealResponse>>())!;
    }

    private static string QueryFor(DateTime day) => "?date=" + day.ToString("yyyy-MM-dd");

    [Fact]
    public async Task GetMeals_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/meals?date=2026-11-20");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMeals_ReturnsOnlyTheChosenDate_WithItems_OrderedByTime()
    {
        await SignInAsync();

        var breakfast = await CreateMealAsync(TargetDay.AddHours(8), MealType.Breakfast, 100);
        var dinner = await CreateMealAsync(TargetDay.AddHours(20), MealType.Dinner, 250);
        await CreateMealAsync(TargetDay.AddDays(-1).AddHours(13), MealType.Lunch);
        await CreateMealAsync(TargetDay.AddDays(1).AddHours(0).AddMinutes(30), MealType.Snack);

        var meals = await GetMealsAsync(QueryFor(TargetDay));

        Assert.Equal(new[] { breakfast.Id, dinner.Id }, meals.Select(m => m.Id));
        Assert.Equal(new[] { MealType.Breakfast, MealType.Dinner }, meals.Select(m => m.Type));
        Assert.All(meals, m => Assert.Equal(2, m.Foods.Count));

        var dinnerResponse = meals.Single(m => m.Id == dinner.Id);
        Assert.Contains(dinnerResponse.Foods, f =>
            f.FoodItemId == ChickenId && f.QuantityGrams == 250 && f.FoodName == "Chicken breast, raw");
        Assert.Contains(dinnerResponse.Foods, f =>
            f.FoodItemId == RiceId && f.QuantityGrams == 300 && f.FoodName == "White rice, cooked");
    }

    [Fact]
    public async Task GetMeals_DoesNotLeakMealsFromOtherUsers()
    {
        var ownerId = await SignInAsync();
        var ownersMeal = await CreateMealAsync(TargetDay.AddHours(12));
        var ownerAuth = _client.DefaultRequestHeaders.Authorization;

        // A second user has no meals on that date and must not see the owner's.
        await SignInAsync();
        var otherUsersMeals = await GetMealsAsync(QueryFor(TargetDay));
        Assert.Empty(otherUsersMeals);

        // The owner still sees the meal, proving the empty result was isolation, not missing data.
        _client.DefaultRequestHeaders.Authorization = ownerAuth;
        var ownersMeals = await GetMealsAsync(QueryFor(TargetDay));
        var meal = Assert.Single(ownersMeals);
        Assert.Equal(ownersMeal.Id, meal.Id);
        Assert.Equal(ownerId, meal.UserId);
    }

    [Fact]
    public async Task GetMeals_WithoutADate_DefaultsToToday()
    {
        await SignInAsync();
        var recent = await CreateMealAsync(DateTime.UtcNow.AddMinutes(-10), MealType.Snack, 75);
        await CreateMealAsync(TargetDay.AddHours(12)); // an older day

        var meals = await GetMealsAsync();

        Assert.Contains(meals, m => m.Id == recent.Id);
        Assert.DoesNotContain(meals, m => m.LoggedAt.Date == TargetDay.Date);
    }

    [Fact]
    public async Task GetMeals_ForADateWithNoMeals_ReturnsAnEmptyList()
    {
        await SignInAsync();
        await CreateMealAsync(TargetDay.AddHours(12));

        var meals = await GetMealsAsync("?date=2000-01-01");

        Assert.Empty(meals);
    }

    [Fact]
    public async Task GetMeals_WithAnInvalidDate_Returns400()
    {
        await SignInAsync();

        var response = await _client.GetAsync("/api/meals?date=not-a-date");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
    }
}
