using Forma.Application.DTOs.Food;

namespace Forma.Application.Interfaces;

public interface IFoodService
{
    Task<FoodListResponse> SearchFoodsAsync(string? query, int page, int pageSize);
}
