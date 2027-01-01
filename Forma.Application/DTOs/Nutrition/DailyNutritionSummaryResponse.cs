namespace Forma.Application.DTOs.Nutrition;

// Totals for one user's meals on one UTC calendar day. Every nutrient is summed from
// FoodItem values per 100 g multiplied by MealFoodItem.QuantityGrams / 100.
public class DailyNutritionSummaryResponse
{
    public DateTime Date { get; set; }
    public int MealCount { get; set; }
    public int FoodItemCount { get; set; }

    public double Calories { get; set; }
    public double Protein { get; set; }
    public double Carbohydrates { get; set; }
    public double Fats { get; set; }
    public double Fiber { get; set; }
    public double Sugar { get; set; }
    public double Sodium { get; set; }
    public double Cholesterol { get; set; }
    public double Potassium { get; set; }
    public double Calcium { get; set; }
    public double Iron { get; set; }
    public double Magnesium { get; set; }
    public double Zinc { get; set; }
    public double VitaminA { get; set; }
    public double VitaminB6 { get; set; }
    public double VitaminB12 { get; set; }
    public double VitaminC { get; set; }
    public double VitaminD { get; set; }
    public double VitaminE { get; set; }
    public double VitaminK { get; set; }
}
