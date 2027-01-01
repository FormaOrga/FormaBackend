using Forma.Application.Services;
using Forma.Domain.Entities;
using Forma.Domain.Enums;

namespace Forma.Tests.Services;

public class NutritionCalculatorTests
{
    private static FoodItem FoodA() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Food A",
        Calories = 100,
        Protein = 10,
        Carbohydrates = 40,
        Fats = 5,
        Fiber = 4,
        Sugar = 8,
        Sodium = 200,
        Cholesterol = 60,
        Potassium = 400,
        Calcium = 100,
        Iron = 3,
        Magnesium = 40,
        Zinc = 2,
        VitaminA = 120,
        VitaminB6 = 0.4,
        VitaminB12 = 2.5,
        VitaminC = 20,
        VitaminD = 5,
        VitaminE = 2,
        VitaminK = 30
    };

    private static FoodItem FoodB() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Food B",
        Calories = 200,
        Protein = 20,
        Carbohydrates = 60,
        Fats = 10,
        Fiber = 8,
        Sugar = 12,
        Sodium = 400,
        Cholesterol = 80,
        Potassium = 600,
        Calcium = 200,
        Iron = 6,
        Magnesium = 80,
        Zinc = 4,
        VitaminA = 300,
        VitaminB6 = 2,
        VitaminB12 = 4,
        VitaminC = 40,
        VitaminD = 10,
        VitaminE = 4,
        VitaminK = 60
    };

    private static Meal MealWith(FoodItem food, double grams) => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Type = MealType.Lunch,
        LoggedAt = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc),
        MealFoodItems =
        {
            new MealFoodItem { Id = Guid.NewGuid(), FoodItemId = food.Id, FoodItem = food, QuantityGrams = grams }
        }
    };

    [Fact]
    public void Summarize_ScalesEveryNutrientByQuantityOver100_AndSumsAcrossMeals()
    {
        // Food A: 200 g -> factor 2. Food B: 150 g -> factor 1.5.
        // Expected totals below are hand calculated as 2*A + 1.5*B for every field.
        var day = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc);
        var meals = new List<Meal> { MealWith(FoodA(), 200), MealWith(FoodB(), 150) };

        var result = NutritionCalculator.Summarize(day, meals);

        Assert.Equal(day, result.Date);
        Assert.Equal(2, result.MealCount);
        Assert.Equal(2, result.FoodItemCount);

        Assert.Equal(500, result.Calories, 6);      // 2*100 + 1.5*200
        Assert.Equal(50, result.Protein, 6);        // 2*10  + 1.5*20
        Assert.Equal(170, result.Carbohydrates, 6); // 2*40  + 1.5*60
        Assert.Equal(25, result.Fats, 6);           // 2*5   + 1.5*10
        Assert.Equal(20, result.Fiber, 6);          // 2*4   + 1.5*8
        Assert.Equal(34, result.Sugar, 6);          // 2*8   + 1.5*12
        Assert.Equal(1000, result.Sodium, 6);       // 2*200 + 1.5*400
        Assert.Equal(240, result.Cholesterol, 6);   // 2*60  + 1.5*80
        Assert.Equal(1700, result.Potassium, 6);    // 2*400 + 1.5*600
        Assert.Equal(500, result.Calcium, 6);       // 2*100 + 1.5*200
        Assert.Equal(15, result.Iron, 6);           // 2*3   + 1.5*6
        Assert.Equal(200, result.Magnesium, 6);     // 2*40  + 1.5*80
        Assert.Equal(10, result.Zinc, 6);           // 2*2   + 1.5*4
        Assert.Equal(690, result.VitaminA, 6);      // 2*120 + 1.5*300
        Assert.Equal(3.8, result.VitaminB6, 6);     // 2*0.4 + 1.5*2
        Assert.Equal(11, result.VitaminB12, 6);     // 2*2.5 + 1.5*4
        Assert.Equal(100, result.VitaminC, 6);      // 2*20  + 1.5*40
        Assert.Equal(25, result.VitaminD, 6);       // 2*5   + 1.5*10
        Assert.Equal(10, result.VitaminE, 6);       // 2*2   + 1.5*4
        Assert.Equal(150, result.VitaminK, 6);      // 2*30  + 1.5*60
    }

    [Fact]
    public void Summarize_ComputesAFractionalQuantityDirectly()
    {
        var food = FoodA(); // 100 kcal and 3 mg iron per 100 g
        var meals = new List<Meal> { MealWith(food, 125) }; // factor 1.25

        var result = NutritionCalculator.Summarize(DateTime.UtcNow.Date, meals);

        Assert.Equal(125, result.Calories, 6); // 100 * 125/100
        Assert.Equal(3.75, result.Iron, 6);   // 3 * 1.25
    }

    [Fact]
    public void Summarize_RoundsTotalsToTwoDecimals()
    {
        var food = FoodA();
        food.Iron = 1; // per 100 g
        var meals = new List<Meal> { MealWith(food, 33.333333) }; // ~0.3333333 g factor

        var result = NutritionCalculator.Summarize(DateTime.UtcNow.Date, meals);

        Assert.Equal(0.33, result.Iron);
    }

    [Fact]
    public void Summarize_WithNoMeals_ReturnsZeroTotals()
    {
        var day = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc);

        var result = NutritionCalculator.Summarize(day, Array.Empty<Meal>());

        Assert.Equal(day, result.Date);
        Assert.Equal(0, result.MealCount);
        Assert.Equal(0, result.FoodItemCount);
        Assert.Equal(0, result.Calories);
        Assert.Equal(0, result.Protein);
        Assert.Equal(0, result.VitaminK);
    }
}
