using Forma.Application.Interfaces;
using Forma.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forma.Api.Controllers;

[ApiController]
[Route("api/exercises")]
[Authorize] 
public class ExerciseController : ControllerBase
{
    private readonly IExerciseService _exerciseService;

    public ExerciseController(IExerciseService exerciseService) => _exerciseService = exerciseService;

    [HttpGet]
    public async Task<IActionResult> GetExercises([FromQuery] Muscle? muscle)
    {
        var response = await _exerciseService.GetExercisesAsync(muscle);
        return Ok(response);
    }
}
