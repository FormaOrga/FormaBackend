using Forma.Application.DTOs.Meal;

namespace Forma.Application.Interfaces;

public interface IMealService
{
    Task<MealResponse> CreateMealAsync(Guid userId, CreateMealRequest request);
}
