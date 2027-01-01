using Forma.Application.DTOs.Food;
using Forma.Application.Interfaces;
using Forma.Domain.Entities;
using Forma.Domain.Interfaces;

namespace Forma.Application.Services;

public class FoodService : IFoodService
{
    public const int MaxPageSize = 50;
    private const int MaxPage = 1_000_000;

    private readonly IFoodItemRepository _foodItems;

    public FoodService(IFoodItemRepository foodItems) => _foodItems = foodItems;

    public async Task<FoodListResponse> SearchFoodsAsync(string? query, int page, int pageSize)
    {
        if (page < 1 || page > MaxPage)
            throw new ArgumentException($"Page must be between 1 and {MaxPage}.");

        if (pageSize < 1 || pageSize > MaxPageSize)
            throw new ArgumentException($"Page size must be between 1 and {MaxPageSize}.");

        var (foods, totalCount) = await _foodItems.SearchAsync(query?.Trim(), page, pageSize);

        return new FoodListResponse
        {
            Foods = foods.Select(MapToFoodResponse).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    private static FoodResponse MapToFoodResponse(FoodItem food) => new()
    {
        Id = food.Id,
        Name = food.Name,
        Calories = food.Calories,
        Protein = food.Protein,
        Carbohydrates = food.Carbohydrates,
        Fats = food.Fats,
        Fiber = food.Fiber,
        Sugar = food.Sugar,
        Sodium = food.Sodium,
        Cholesterol = food.Cholesterol,
        Potassium = food.Potassium,
        Calcium = food.Calcium,
        Iron = food.Iron,
        Magnesium = food.Magnesium,
        Zinc = food.Zinc,
        VitaminA = food.VitaminA,
        VitaminB6 = food.VitaminB6,
        VitaminB12 = food.VitaminB12,
        VitaminC = food.VitaminC,
        VitaminD = food.VitaminD,
        VitaminE = food.VitaminE,
        VitaminK = food.VitaminK
    };
}
