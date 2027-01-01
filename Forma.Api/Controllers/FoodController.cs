using Forma.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forma.Api.Controllers;

[ApiController]
[Route("api/foods")]
[Authorize]
public class FoodController : ControllerBase
{
    private readonly IFoodService _foodService;

    public FoodController(IFoodService foodService) => _foodService = foodService;

    [HttpGet]
    public async Task<IActionResult> GetFoods([FromQuery] string? query = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var response = await _foodService.SearchFoodsAsync(query, page, pageSize);
        return Ok(response);
    }
}
