using Forma.Application.DTOs.Exercise;
using Forma.Domain.Enums;

namespace Forma.Application.Interfaces;

public interface IExerciseService
{
    Task<IReadOnlyList<ExerciseResponse>> GetExercisesAsync(Muscle? muscle);
}
