using Forma.Application.DTOs.Exercise;
using Forma.Application.Interfaces;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;

namespace Forma.Application.Services;

public class ExerciseService : IExerciseService
{
    private readonly IExerciseRepository _exerciseRepository;

    public ExerciseService(IExerciseRepository exerciseRepository) => _exerciseRepository = exerciseRepository; // Dependency injection of the exercise repository

    public async Task<IReadOnlyList<ExerciseResponse>> GetExercisesAsync(Muscle? muscle)
    {
        if (muscle.HasValue && !Enum.IsDefined(muscle.Value))
            throw new ArgumentException($"'{(int)muscle.Value}' is not a valid muscle.");

        var exercises = await _exerciseRepository.GetAllAsync(muscle);

        return exercises.Select(MapToResponse).ToList();
    }

    private static ExerciseResponse MapToResponse(Exercise exercise) => new()
    {
        Id = exercise.Id,
        Name = exercise.Name,
        Equipment = exercise.Equipment,
        Difficulty = exercise.Difficulty,
        Muscles = exercise.MuscleInvolvements
            .OrderByDescending(m => m.PercentageContribution)
            .Select(m => new ExerciseMuscleResponse
            {
                Muscle = m.Muscle,
                MuscleName = m.Muscle.ToString(),
                PercentageContribution = m.PercentageContribution
            }).ToList()
    };
}
