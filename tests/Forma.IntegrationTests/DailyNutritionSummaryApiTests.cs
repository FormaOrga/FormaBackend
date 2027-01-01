using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Forma.Application.DTOs.Meal;
using Forma.Application.DTOs.Nutrition;
using Forma.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class DailyNutritionSummaryApiTests
{
    private static readonly Guid AppleId = Guid.Parse("8d978327-7ec8-5285-ac0e-293aacb6b55f");
    private static readonly Guid ChickenId = Guid.Parse("5b766ef3-97c6-54ab-9585-8ab8cc5655c5");

    private static readonly DateTime TargetDay = DateTime.UtcNow.Date.AddDays(-5);

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public DailyNutritionSummaryApiTests(ApiFactory factory)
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

    private async Task CreateMealAsync(DateTime loggedAt, params (Guid FoodId, double Grams)[] foods)
    {
        var request = new CreateMealRequest
        {
            Type = MealType.Lunch,
            LoggedAt = loggedAt,
            Foods = foods.Select(f => new CreateMealFoodRequest
            {
                FoodItemId = f.FoodId,
                QuantityGrams = f.Grams
            }).ToList()
        };

        var response = await _client.PostAsJsonAsync("/api/meals", request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    private async Task<DailyNutritionSummaryResponse> GetSummaryAsync(DateTime? day = null)
    {
        var query = day is null ? "" : "?date=" + day.Value.ToString("yyyy-MM-dd");
        var response = await _client.GetAsync("/api/meals/summary" + query);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<DailyNutritionSummaryResponse>())!;
    }

    [Fact]
    public async Task GetSummary_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/meals/summary?date=2026-11-20");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetSummary_ReturnsTheHandCalculatedTotalsForTheKnownMeals()
    {
        await SignInAsync();

        // Chicken breast 200 g (factor 2) + Apple 150 g (factor 1.5), values per 100 g from foods.json.
        await CreateMealAsync(TargetDay.AddHours(13), (ChickenId, 200), (AppleId, 150));

        var summary = await GetSummaryAsync(TargetDay);

        Assert.Equal(TargetDay, summary.Date);
        Assert.Equal(1, summary.MealCount);
        Assert.Equal(2, summary.FoodItemCount);

        Assert.Equal(318, summary.Calories, 2);      // 120*2 + 52*1.5
        Assert.Equal(45.45, summary.Protein, 2);   // 22.5*2 + 0.3*1.5
        Assert.Equal(20.7, summary.Carbohydrates, 2);
        Assert.Equal(5.5, summary.Fats, 2);
        Assert.Equal(3.6, summary.Fiber, 2);
        Assert.Equal(15.6, summary.Sugar, 2);
        Assert.Equal(149.5, summary.Sodium, 2);
        Assert.Equal(170, summary.Cholesterol, 2);
        Assert.Equal(672.5, summary.Potassium, 2);
        Assert.Equal(39, summary.Calcium, 2);
        Assert.Equal(2.26, summary.Iron, 2);
        Assert.Equal(63.5, summary.Magnesium, 2);
        Assert.Equal(1.96, summary.Zinc, 2);
        Assert.Equal(16.5, summary.VitaminA, 2);
        Assert.Equal(1.26, summary.VitaminB6, 2);
        Assert.Equal(0.6, summary.VitaminB12, 2);
        Assert.Equal(6.9, summary.VitaminC, 2);
        Assert.Equal(0.2, summary.VitaminD, 2);
        Assert.Equal(0.81, summary.VitaminE, 2);
        Assert.Equal(3.3, summary.VitaminK, 2);
    }

    [Fact]
    public async Task GetSummary_OnlyCountsMealsFromTheChosenDate()
    {
        await SignInAsync();
        await CreateMealAsync(TargetDay.AddHours(13), (ChickenId, 200), (AppleId, 150)); // 318 kcal
        await CreateMealAsync(TargetDay.AddDays(-1).AddHours(13), (ChickenId, 100));      // 120 kcal

        var target = await GetSummaryAsync(TargetDay);
        var previousDay = await GetSummaryAsync(TargetDay.AddDays(-1));

        Assert.Equal(318, target.Calories, 2);
        Assert.Equal(1, target.MealCount);
        Assert.Equal(120, previousDay.Calories, 2);
        Assert.Equal(1, previousDay.MealCount);
    }

    [Fact]
    public async Task GetSummary_NeverCountsAnotherUsersMeals()
    {
        await SignInAsync();
        await CreateMealAsync(TargetDay.AddHours(13), (ChickenId, 200)); // 240 kcal

        await SignInAsync(); // second user

        var summary = await GetSummaryAsync(TargetDay);

        Assert.Equal(0, summary.MealCount);
        Assert.Equal(0, summary.FoodItemCount);
        Assert.Equal(0, summary.Calories);
        Assert.Equal(0, summary.Protein);
    }

    [Fact]
    public async Task GetSummary_ForADayWithoutMeals_ReturnsZeros()
    {
        await SignInAsync();

        var summary = await GetSummaryAsync(new DateTime(2000, 1, 1));

        Assert.Equal(0, summary.MealCount);
        Assert.Equal(0, summary.Calories);
        Assert.Equal(0, summary.VitaminK);
    }
}
