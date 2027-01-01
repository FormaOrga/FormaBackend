using Forma.Application.DTOs.Meal;
using Forma.Application.DTOs.Nutrition;
using Forma.Application.Exceptions;
using Forma.Application.Interfaces;
using Forma.Domain.Entities;
using Forma.Domain.Interfaces;

namespace Forma.Application.Services;

public class MealService : IMealService
{
    private readonly IMealRepository _meals;
    private readonly IFoodItemRepository _foodItems;

    public MealService(IMealRepository meals, IFoodItemRepository foodItems)
    {
        _meals = meals;
        _foodItems = foodItems;
    }

    public async Task<MealResponse> CreateMealAsync(Guid userId, CreateMealRequest request)
    {
        // Check every food before adding anything, so an unknown id leaves no meal or items behind.
        var requestedFoodIds = request.Foods.Select(f => f.FoodItemId).Distinct().ToList();
        var existingIds = await _foodItems.GetExistingIdsAsync(requestedFoodIds);
        var missingIds = requestedFoodIds.Where(id => !existingIds.Contains(id)).ToList();

        if (missingIds.Count == 1)
            throw new NotFoundException($"Food item with ID '{missingIds[0]}' not found.");

        if (missingIds.Count > 1)
            throw new NotFoundException($"Food items not found: {string.Join(", ", missingIds.Select(id => $"'{id}'"))}.");

        var meal = new Meal
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = request.Type!.Value,
            LoggedAt = AsUtc(request.LoggedAt),
            Notes = request.Notes,
            MealFoodItems = request.Foods.Select(food => new MealFoodItem
            {
                Id = Guid.NewGuid(),
                FoodItemId = food.FoodItemId,
                QuantityGrams = food.QuantityGrams
            }).ToList()
        };

        // The meal and all of its items are tracked together and saved in one SaveChanges call.
        await _meals.AddAsync(meal);
        await _meals.SaveChangesAsync();

        var saved = await _meals.GetByIdWithItemsAsync(meal.Id);
        return MapToMealResponse(saved!);
    }

    public async Task<IReadOnlyList<MealResponse>> GetMealsByDateAsync(Guid userId, DateTime? date)
    {
        // Meals are stored as UTC timestamps, so "the chosen date" is a UTC calendar day.
        var day = date?.Date ?? DateTime.UtcNow.Date;
        var fromUtc = AsUtc(day);
        var toUtc = fromUtc.AddDays(1);

        var meals = await _meals.GetByUserIdAndDateAsync(userId, fromUtc, toUtc);

        return meals.Select(MapToMealResponse).ToList();
    }

    public async Task<DailyNutritionSummaryResponse> GetDailySummaryAsync(Guid userId, DateTime? date)
    {
        var day = date?.Date ?? DateTime.UtcNow.Date;
        var fromUtc = AsUtc(day);
        var toUtc = fromUtc.AddDays(1);

        var meals = await _meals.GetByUserIdAndDateAsync(userId, fromUtc, toUtc);

        return NutritionCalculator.Summarize(fromUtc, meals);
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static MealResponse MapToMealResponse(Meal meal) => new()
    {
        Id = meal.Id,
        UserId = meal.UserId,
        Type = meal.Type,
        LoggedAt = meal.LoggedAt,
        Notes = meal.Notes,
        Foods = meal.MealFoodItems
            .OrderBy(i => i.FoodItemId)
            .ThenBy(i => i.QuantityGrams)
            .Select(i => new MealFoodItemResponse
            {
                Id = i.Id,
                FoodItemId = i.FoodItemId,
                FoodName = i.FoodItem?.Name ?? string.Empty,
                QuantityGrams = i.QuantityGrams
            })
            .ToList()
    };
}
