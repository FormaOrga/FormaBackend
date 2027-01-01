using Forma.Application.DTOs.Nutrition;
using Forma.Domain.Entities;

namespace Forma.Application.Services;

// Pure math for daily nutrition totals, kept separate from repositories and HTTP so the
// per-100 g scaling can be unit tested with hand-calculated numbers.
public static class NutritionCalculator
{
    // Nutrition labels and the seeded values use at most a few decimal places; rounding the
    // final sums removes binary floating-point noise such as 0.30000000000000004.
    private const int DecimalPlaces = 2;

    public static DailyNutritionSummaryResponse Summarize(DateTime date, IEnumerable<Meal> meals)
    {
        var mealList = meals as IReadOnlyList<Meal> ?? meals.ToList();

        var summary = new DailyNutritionSummaryResponse
        {
            Date = date,
            MealCount = mealList.Count
        };

        foreach (var meal in mealList)
        {
            foreach (var item in meal.MealFoodItems)
            {
                var food = item.FoodItem
                    ?? throw new InvalidOperationException($"Meal food item '{item.Id}' has no loaded FoodItem.");

                // FoodItem nutrition values are all per 100 g.
                var factor = item.QuantityGrams / 100.0;
                summary.FoodItemCount++;

                summary.Calories += food.Calories * factor;
                summary.Protein += food.Protein * factor;
                summary.Carbohydrates += food.Carbohydrates * factor;
                summary.Fats += food.Fats * factor;
                summary.Fiber += food.Fiber * factor;
                summary.Sugar += food.Sugar * factor;
                summary.Sodium += food.Sodium * factor;
                summary.Cholesterol += food.Cholesterol * factor;
                summary.Potassium += food.Potassium * factor;
                summary.Calcium += food.Calcium * factor;
                summary.Iron += food.Iron * factor;
                summary.Magnesium += food.Magnesium * factor;
                summary.Zinc += food.Zinc * factor;
                summary.VitaminA += food.VitaminA * factor;
                summary.VitaminB6 += food.VitaminB6 * factor;
                summary.VitaminB12 += food.VitaminB12 * factor;
                summary.VitaminC += food.VitaminC * factor;
                summary.VitaminD += food.VitaminD * factor;
                summary.VitaminE += food.VitaminE * factor;
                summary.VitaminK += food.VitaminK * factor;
            }
        }

        RoundTotals(summary);
        return summary;
    }

    private static void RoundTotals(DailyNutritionSummaryResponse s)
    {
        s.Calories = Round(s.Calories);
        s.Protein = Round(s.Protein);
        s.Carbohydrates = Round(s.Carbohydrates);
        s.Fats = Round(s.Fats);
        s.Fiber = Round(s.Fiber);
        s.Sugar = Round(s.Sugar);
        s.Sodium = Round(s.Sodium);
        s.Cholesterol = Round(s.Cholesterol);
        s.Potassium = Round(s.Potassium);
        s.Calcium = Round(s.Calcium);
        s.Iron = Round(s.Iron);
        s.Magnesium = Round(s.Magnesium);
        s.Zinc = Round(s.Zinc);
        s.VitaminA = Round(s.VitaminA);
        s.VitaminB6 = Round(s.VitaminB6);
        s.VitaminB12 = Round(s.VitaminB12);
        s.VitaminC = Round(s.VitaminC);
        s.VitaminD = Round(s.VitaminD);
        s.VitaminE = Round(s.VitaminE);
        s.VitaminK = Round(s.VitaminK);
    }

    private static double Round(double value) =>
        Math.Round(value, DecimalPlaces, MidpointRounding.AwayFromZero);
}
