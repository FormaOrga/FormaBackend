namespace Forma.Application.DTOs.Meal;

public class CreateMealFoodRequest
{
    public Guid FoodItemId { get; set; }
    public double QuantityGrams { get; set; }
}
