using Forma.Application.DTOs.Workout;
using Forma.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    [HttpGet]
    public async Task<IActionResult> GetWorkouts([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var response = await _workoutService.GetWorkoutsAsync(userId, page, pageSize);
        return Ok(response);
    }

    [HttpPost("sync")]
    public async Task<IActionResult> SyncWorkout([FromBody] SyncWorkoutRequest request)
    {
        var userId = GetCurrentUserId();
        var response = await _workoutService.SyncWorkoutAsync(userId, request);
        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetWorkoutById([FromRoute] Guid id)
    {
        var userId = GetCurrentUserId();
        var response = await _workoutService.GetWorkoutByIdAsync(userId, id);
        return Ok(response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateWorkout([FromRoute] Guid id, [FromBody] UpdateWorkoutRequest request)
    {
        var userId = GetCurrentUserId();
        var response = await _workoutService.UpdateWorkoutAsync(userId, id, request);
        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteWorkout([FromRoute] Guid id)
    {
        var userId = GetCurrentUserId();
        await _workoutService.DeleteWorkoutAsync(userId, id);
        return NoContent();
    }
}
