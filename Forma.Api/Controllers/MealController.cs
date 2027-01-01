using System.Security.Claims;
using Forma.Application.DTOs.Meal;
using Forma.Application.DTOs.Nutrition;
using Forma.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forma.Api.Controllers;

[ApiController]
[Route("api/meals")]
[Authorize]
public class MealController : ControllerBase
{
    private readonly IMealService _mealService;

    public MealController(IMealService mealService) => _mealService = mealService;

    private Guid GetCurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<ActionResult<MealResponse>> CreateMeal([FromBody] CreateMealRequest request)
    {
        var response = await _mealService.CreateMealAsync(GetCurrentUserId(), request);
        return Ok(response);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MealResponse>>> GetMealsByDate([FromQuery] DateTime? date)
    {
        var response = await _mealService.GetMealsByDateAsync(GetCurrentUserId(), date);
        return Ok(response);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DailyNutritionSummaryResponse>> GetDailySummary([FromQuery] DateTime? date)
    {
        var response = await _mealService.GetDailySummaryAsync(GetCurrentUserId(), date);
        return Ok(response);
    }
}
