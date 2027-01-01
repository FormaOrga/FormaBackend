using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Forma.Application.DTOs.Meal;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class MealApiTests
{
    private static readonly Guid AppleId = Guid.Parse("8d978327-7ec8-5285-ac0e-293aacb6b55f");
    private static readonly Guid ChickenId = Guid.Parse("5b766ef3-97c6-54ab-9585-8ab8cc5655c5");
    private static readonly Guid RiceId = Guid.Parse("bc8deed0-5256-5ea6-bc39-a1005d019236");

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public MealApiTests(ApiFactory factory)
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

    private static DateTime MealTime()
    {
        var loggedAt = DateTime.UtcNow.Date.AddHours(12).AddMinutes(30);
        return loggedAt.AddTicks(-(loggedAt.Ticks % TimeSpan.TicksPerSecond));
    }

    private static CreateMealRequest ValidMeal() => new()
    {
        Type = MealType.Lunch,
        LoggedAt = MealTime(),
        Notes = "Chicken, rice and apple",
        Foods =
        {
            new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = 200 },
            new CreateMealFoodRequest { FoodItemId = RiceId, QuantityGrams = 250 },
            new CreateMealFoodRequest { FoodItemId = AppleId, QuantityGrams = 150 }
        }
    };

    [Fact]
    public async Task CreateMeal_WithoutToken_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/meals", ValidMeal());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateMeal_WithAValidRequest_SavesTheMealAndItemsForTheLoggedInUser()
    {
        var userId = await SignInAsync();
        var request = ValidMeal();

        var response = await _client.PostAsJsonAsync("/api/meals", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MealResponse>();
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal(userId, body.UserId);
        Assert.Equal(MealType.Lunch, body.Type);
        Assert.Equal(request.LoggedAt, body.LoggedAt);
        Assert.Equal("Chicken, rice and apple", body.Notes);
        Assert.Equal(3, body.Foods.Count);
        Assert.Contains(body.Foods, f => f.FoodItemId == ChickenId && f.QuantityGrams == 200 && f.FoodName == "Chicken breast, raw");
        Assert.Contains(body.Foods, f => f.FoodItemId == RiceId && f.QuantityGrams == 250 && f.FoodName == "White rice, cooked");
        Assert.Contains(body.Foods, f => f.FoodItemId == AppleId && f.QuantityGrams == 150 && f.FoodName == "Apple, raw");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();

        var meal = Assert.Single(await db.Meals
            .Include(m => m.MealFoodItems)
            .Where(m => m.UserId == userId)
            .ToListAsync());

        Assert.Equal(body.Id, meal.Id);
        Assert.Equal(MealType.Lunch, meal.Type);
        Assert.Equal(request.LoggedAt, meal.LoggedAt);
        Assert.Equal(3, meal.MealFoodItems.Count);
        Assert.All(meal.MealFoodItems, item => Assert.Equal(meal.Id, item.MealId));
        Assert.Equal(200, meal.MealFoodItems.Single(i => i.FoodItemId == ChickenId).QuantityGrams);
        Assert.Equal(250, meal.MealFoodItems.Single(i => i.FoodItemId == RiceId).QuantityGrams);
        Assert.Equal(150, meal.MealFoodItems.Single(i => i.FoodItemId == AppleId).QuantityGrams);
    }

    [Fact]
    public async Task CreateMeal_TakesTheUserIdFromTheToken_EvenWhenTheBodyContainsOne()
    {
        var userId = await SignInAsync();
        var request = ValidMeal();
        var spoofedBody = new
        {
            userId = Guid.NewGuid(),
            type = request.Type,
            loggedAt = request.LoggedAt,
            notes = request.Notes,
            foods = request.Foods
        };

        var response = await _client.PostAsJsonAsync("/api/meals", spoofedBody);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MealResponse>();
        Assert.Equal(userId, body!.UserId);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        var meal = Assert.Single(await db.Meals.Include(m => m.MealFoodItems).Where(m => m.UserId == userId).ToListAsync());
        Assert.Equal(userId, meal.UserId);
    }

    [Fact]
    public async Task CreateMeal_WithAnUnknownFoodId_Returns404_AndSavesNothing()
    {
        var userId = await SignInAsync();
        var request = ValidMeal();
        request.Foods.Add(new CreateMealFoodRequest { FoodItemId = Guid.NewGuid(), QuantityGrams = 100 });

        var response = await _client.PostAsJsonAsync("/api/meals", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(0, await db.Meals.CountAsync(m => m.UserId == userId));
        Assert.Equal(0, await db.MealFoodItems.CountAsync(i => i.Meal.UserId == userId));
    }

    [Theory]
    [MemberData(nameof(InvalidMealBodies))]
    public async Task CreateMeal_WithAnInvalidBody_Returns400_AndSavesNothing(CreateMealRequest request)
    {
        var userId = await SignInAsync();

        var response = await _client.PostAsJsonAsync("/api/meals", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        Assert.Equal(0, await db.Meals.CountAsync(m => m.UserId == userId));
        Assert.Equal(0, await db.MealFoodItems.CountAsync(i => i.Meal.UserId == userId));
    }

    public static IEnumerable<object[]> InvalidMealBodies()
    {
        yield return new object[] { new CreateMealRequest
        {
            Type = MealType.Lunch,
            LoggedAt = MealTime(),
            Foods = new List<CreateMealFoodRequest>()
        }};
        yield return new object[] { new CreateMealRequest
        {
            Type = MealType.Lunch,
            LoggedAt = MealTime(),
            Foods = { new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = 0 } }
        }};
        yield return new object[] { new CreateMealRequest
        {
            Type = MealType.Lunch,
            LoggedAt = MealTime(),
            Foods = { new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = -50 } }
        }};
        yield return new object[] { new CreateMealRequest
        {
            Type = MealType.Lunch,
            LoggedAt = DateTime.UtcNow.AddDays(1),
            Foods = { new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = 200 } }
        }};
        yield return new object[] { new CreateMealRequest
        {
            Type = null,
            LoggedAt = MealTime(),
            Foods = { new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = 200 } }
        }};
        yield return new object[] { new CreateMealRequest
        {
            Type = (MealType)99,
            LoggedAt = MealTime(),
            Foods = { new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = 200 } }
        }};
        yield return new object[] { new CreateMealRequest
        {
            Type = MealType.Lunch,
            LoggedAt = default,
            Foods = { new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = 200 } }
        }};
    }
}
