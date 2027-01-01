using Forma.Domain.Enums;

namespace Forma.Application.DTOs.Meal;

public class MealResponse
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public MealType Type { get; set; }
    public DateTime LoggedAt { get; set; }
    public string? Notes { get; set; }
    public List<MealFoodItemResponse> Foods { get; set; } = new();
}
