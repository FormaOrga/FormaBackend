using Forma.Domain.Entities;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class FoodSeedTests
{
    private static readonly Guid AppleId = Guid.Parse("8d978327-7ec8-5285-ac0e-293aacb6b55f");

    private readonly ApiFactory _factory;

    public FoodSeedTests(ApiFactory factory) => _factory = factory;

    private async Task<List<FoodItem>> GetFoodsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
        return await db.Set<FoodItem>().AsNoTracking().ToListAsync();
    }

    [Fact]
    public async Task FreshDatabase_ContainsTheSeededFoodsWithFixedIdsAndPer100gValues()
    {
        var foods = await GetFoodsAsync();

        Assert.Equal(135, foods.Count);
        Assert.Equal(foods.Count, foods.Select(f => f.Id).Distinct().Count());
        Assert.Equal(foods.Count, foods.Select(f => f.Name).Distinct().Count());

        var apple = Assert.Single(foods, f => f.Id == AppleId);
        Assert.Equal("Apple, raw", apple.Name);
        Assert.Equal(52, apple.Calories);
        Assert.Equal(13.8, apple.Carbohydrates);
        Assert.Equal(10.4, apple.Sugar);
        Assert.Equal(2.4, apple.Fiber);
        Assert.Equal(107, apple.Potassium);
    }

    [Fact]
    public async Task SeededFoods_CoverAVarietyOfCommonFoodsWithCompleteNutritionValues()
    {
        var foods = await GetFoodsAsync();

        Assert.All(foods, f =>
        {
            Assert.False(string.IsNullOrWhiteSpace(f.Name));
            Assert.True(f.Calories >= 0, $"{f.Name} has negative calories.");
            Assert.True(f.Protein >= 0 && f.Carbohydrates >= 0 && f.Fats >= 0, $"{f.Name} has negative macros.");
            Assert.True(f.Fiber >= 0 && f.Sugar >= 0 && f.Sodium >= 0 && f.Cholesterol >= 0, $"{f.Name} has negative values.");
            Assert.True(f.Potassium >= 0 && f.Calcium >= 0 && f.Iron >= 0 && f.Magnesium >= 0 && f.Zinc >= 0, $"{f.Name} has negative minerals.");
            Assert.True(f.VitaminA >= 0 && f.VitaminB6 >= 0 && f.VitaminB12 >= 0 && f.VitaminC >= 0
                && f.VitaminD >= 0 && f.VitaminE >= 0 && f.VitaminK >= 0, $"{f.Name} has negative vitamins.");
        });

        Assert.Contains(foods, f => f.Name == "Chicken breast, raw" && f.Protein > 20);
        Assert.Contains(foods, f => f.Name == "Salmon, Atlantic raw" && f.VitaminD > 0);
        Assert.Contains(foods, f => f.Name == "Spinach, raw" && f.VitaminK > 100);
        Assert.Contains(foods, f => f.Name == "Cheddar cheese" && f.Calcium > 500);
        Assert.Contains(foods, f => f.Name == "Olive oil" && f.Fats == 100);
        Assert.Contains(foods, f => f.Name == "Oats, dry" && f.Fiber > 10);
        Assert.Contains(foods, f => f.Name == "Lentils, cooked" && f.Fiber > 7);
        Assert.Contains(foods, f => f.Name == "Greek yogurt, plain nonfat" && f.Protein > 10);
        Assert.Contains(foods, f => f.Name == "Whole milk" && f.Calories > 50);
    }

    [Fact]
    public async Task RestartingTheSeeder_DoesNotDuplicateFoodsOrExercises()
    {
        var foodsBefore = await GetFoodsAsync();
        int exercisesBefore;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
            exercisesBefore = await db.Set<Exercise>().CountAsync();
        }

        // Simulate restarting the API: Program calls DataSeeder.SeedAsync() on every startup.
        for (var i = 0; i < 2; i++)
        {
            using var scope = _factory.Services.CreateScope();
            var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
            await seeder.SeedAsync();
        }

        var foodsAfter = await GetFoodsAsync();
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FormaDbContext>();
            Assert.Equal(exercisesBefore, await db.Set<Exercise>().CountAsync());
        }

        Assert.Equal(foodsBefore.Count, foodsAfter.Count);
        Assert.Equal(foodsBefore.Select(f => f.Id).OrderBy(id => id), foodsAfter.Select(f => f.Id).OrderBy(id => id));
    }
}
