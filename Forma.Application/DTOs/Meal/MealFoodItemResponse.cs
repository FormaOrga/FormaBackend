namespace Forma.Application.DTOs.Meal;

public class MealFoodItemResponse
{
    public Guid Id { get; set; }
    public Guid FoodItemId { get; set; }
    public string FoodName { get; set; } = string.Empty;
    public double QuantityGrams { get; set; }
}
