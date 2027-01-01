using Forma.Application.DTOs.Meal;
using Forma.Application.DTOs.Nutrition;

namespace Forma.Application.Interfaces;

public interface IMealService
{
    Task<MealResponse> CreateMealAsync(Guid userId, CreateMealRequest request);
    Task<IReadOnlyList<MealResponse>> GetMealsByDateAsync(Guid userId, DateTime? date);
    Task<DailyNutritionSummaryResponse> GetDailySummaryAsync(Guid userId, DateTime? date);
}
