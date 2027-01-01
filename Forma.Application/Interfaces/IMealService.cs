using Forma.Application.DTOs.Meal;

namespace Forma.Application.Interfaces;

public interface IMealService
{
    Task<MealResponse> CreateMealAsync(Guid userId, CreateMealRequest request);
    Task<IReadOnlyList<MealResponse>> GetMealsByDateAsync(Guid userId, DateTime? date);
}
