using System.Security.Claims;
using Forma.Application.DTOs.Hydration;
using Forma.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forma.Api.Controllers;

[ApiController]
[Route("api/hydration")]
[Authorize]
public class HydrationController : ControllerBase
{
    private readonly IHydrationService _hydrationService;

    public HydrationController(IHydrationService hydrationService) => _hydrationService = hydrationService;

    private Guid GetCurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<ActionResult<WaterIntakeResponse>> LogWaterIntake([FromBody] LogWaterIntakeRequest request)
    {
        var response = await _hydrationService.LogWaterIntakeAsync(GetCurrentUserId(), request);
        return Ok(response);
    }

    [HttpGet("today")]
    public async Task<ActionResult<HydrationTodayResponse>> GetToday()
    {
        var response = await _hydrationService.GetTodayAsync(GetCurrentUserId());
        return Ok(response);
    }
}
