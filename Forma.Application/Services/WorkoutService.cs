using Forma.Application.DTOs.Workout;
using Forma.Application.Exceptions;
using Forma.Application.Interfaces;
using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Domain.Models;

namespace Forma.Application.Services;

public class WorkoutService : IWorkoutService
{
    private readonly IWorkoutRepository _workoutRepository;
    private readonly IExerciseRepository _exerciseRepository;

    private const int MaxPageSize = 50;
    private const int MaxPage = 1_000_000;   // keeps (page - 1) * pageSize inside the int range

    public WorkoutService(
        IWorkoutRepository workoutRepository,
        IExerciseRepository exerciseRepository )
    {
        _workoutRepository = workoutRepository;
        _exerciseRepository = exerciseRepository;
    }

    public async Task<WorkoutResponse> SyncWorkoutAsync(Guid userId, SyncWorkoutRequest request)
    {
        // validate all exercises IDs exist before saving anything
        foreach (var exerciseRequest in request.Exercises)
        {
            var exercise = await _exerciseRepository.GetByIdAsync(exerciseRequest.ExerciseId);
            if (exercise is null)
                throw new NotFoundException($"Exercise with ID '{exerciseRequest.ExerciseId}' not found.");
        }

        var workout = new Workout
        {
            UserId = userId,
            Date = DateTime.SpecifyKind(request.Date, DateTimeKind.Utc),
            StartTime = DateTime.SpecifyKind(request.StartTime, DateTimeKind.Utc),
            EndTime = DateTime.SpecifyKind(request.EndTime, DateTimeKind.Utc),
            Notes = request.Notes,
            WorkoutExercises = request.Exercises.Select((exerciseRequest, index) =>
            new WorkoutExercise
            {
                ExerciseId = exerciseRequest.ExerciseId,
                Order = exerciseRequest.Order,
                Sets = exerciseRequest.Sets.Select(SetRequest =>
                new Set
                {
                    SetNumber = SetRequest.SetNumber,
                    Reps = SetRequest.Reps,
                    Weight = SetRequest.Weight,
                    Type = SetRequest.SetType,
                    RPE = SetRequest.RPE,
                    RestSeconds = SetRequest.RestSeconds
                }).ToList()
            }).ToList()
        };

        await _workoutRepository.AddAsync(workout);
        await _workoutRepository.SaveChangesAsync();

        var saved = await _workoutRepository.GetByIdWithDetailsAsync(workout.Id);
        return MapToWorkoutResponse(saved!);
    }

    public async Task<WorkoutListResponse> GetWorkoutsAsync(Guid userId, int page, int pageSize)
    {
        if (page < 1 || page > MaxPage)
            throw new ArgumentException($"Page must be between 1 and {MaxPage}.");

        if (pageSize < 1 || pageSize > MaxPageSize)
            throw new ArgumentException($"Page size must be between 1 and {MaxPageSize}.");

        var (workouts, totalCount) = await _workoutRepository.GetByUserIdAsync(userId, page, pageSize);

        return new WorkoutListResponse
        {
            Workouts = workouts.Select(MapToWorkoutSummaryResponse).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<WorkoutResponse> GetWorkoutByIdAsync(Guid userId, Guid workoutId)
    {
        var workout = await _workoutRepository.GetByIdWithDetailsAsync(workoutId);

        if (workout is null)
            throw new NotFoundException("Workout not found.");

        if (workout.UserId != userId)
            throw new ForbiddenException("You do not have access to this workout.");

        return MapToWorkoutResponse(workout);
    }

    // mappers

    private static WorkoutResponse MapToWorkoutResponse(Workout workout) => new()
    {
        Id = workout.Id,
        Date = workout.Date,
        StartTime = workout.StartTime,
        EndTime = workout.EndTime,
        DurationMinutes = workout.DurationMinutes,
        Notes = workout.Notes,
        Exercises = workout.WorkoutExercises
            .OrderBy(we => we.Order)
            .Select(we => new WorkoutExerciseResponse
            {
                Id = we.Id,
                ExerciseId = we.ExerciseId,
                ExerciseName = we.Exercise.Name,
                Order = we.Order,
                Sets = we.Sets
                    .OrderBy(s => s.SetNumber)
                    .Select(s => new SetResponse
                    {
                        Id = s.Id,
                        SetNumber = s.SetNumber,
                        Reps = s.Reps,
                        Weight = s.Weight,
                        Type = s.Type,
                        RPE = s.RPE,
                        RestSeconds = s.RestSeconds
                    }).ToList()
            }).ToList()
    };

    private static WorkoutSummaryResponse MapToWorkoutSummaryResponse(WorkoutSummary workout) => new()
    {
        Id = workout.Id,
        Date = workout.Date,
        StartTime = workout.StartTime,
        EndTime = workout.EndTime,
        DurationMinutes = workout.DurationMinutes,
        Notes = workout.Notes,
        TotalExercises = workout.TotalExercises,
        TotalSets = workout.TotalSets
    };
}
