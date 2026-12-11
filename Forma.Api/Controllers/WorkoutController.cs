using Forma.Application.DTOs.Workout;
using Forma.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Asn1.Crmf;
using System.Security.Claims;

namespace Forma.Api.Controllers;

[ApiController]
[Route("api/workouts")]
[Authorize]
public class WorkoutController : ControllerBase
{
    private readonly IWorkoutService _workoutService;

    public WorkoutController(IWorkoutService workoutService) => _workoutService = workoutService;

    private Guid GetCurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("sync")]
    public async Task<IActionResult> SyncWorkout([FromBody] SyncWorkoutRequest request)
    {
        var userId = GetCurrentUserId();
        var response = await _workoutService.SyncWorkoutAsync(userId, request);
        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetWorkoutById([FromBody] Guid id)
    {
        var userId = GetCurrentUserId();
        var response = await _workoutService.GetWorkoutByIdAsync(userId, id);
        return Ok(response);
    }
}
