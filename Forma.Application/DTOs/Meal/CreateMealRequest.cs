using Forma.Domain.Enums;

namespace Forma.Application.DTOs.Meal;

public class CreateMealRequest
{
    public MealType? Type { get; set; }
    public DateTime LoggedAt { get; set; }
    public string? Notes { get; set; }
    public List<CreateMealFoodRequest> Foods { get; set; } = new();
}
