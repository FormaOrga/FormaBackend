using Forma.Application.DTOs.Workout;
using Forma.Application.Exceptions;
using Forma.Application.Interfaces;
using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Domain.Models;
using Forma.Domain.Exceptions;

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
        // A retry with the same client id gets the workout that was already saved.
        var existing = await _workoutRepository.GetByClientIdWithDetailsAsync(userId, request.ClientId);
        if (existing is not null)
            return MapToWorkoutResponse(existing);

        // validate all exercises IDs exist before saving anything
        // One query for all exercises, instead of one per exercise.
        var requestedIds = request.Exercises.Select(e => e.ExerciseId).Distinct().ToList();
        var existingIds = await _exerciseRepository.GetExistingIdsAsync(requestedIds);
        var missingIds = requestedIds.Where(id => !existingIds.Contains(id)).ToList();

        if (missingIds.Count == 1)
            throw new NotFoundException($"Exercise with ID '{missingIds[0]}' not found.");

        if (missingIds.Count > 1)
            throw new NotFoundException($"Exercises not found: {string.Join(", ", missingIds.Select(id => $"'{id}'"))}.");

        var workout = new Workout
        {
            UserId = userId,
            ClientId = request.ClientId,
            Date = DateTime.SpecifyKind(request.Date, DateTimeKind.Utc),
            StartTime = DateTime.SpecifyKind(request.StartTime, DateTimeKind.Utc),
            EndTime = DateTime.SpecifyKind(request.EndTime, DateTimeKind.Utc),
            Notes = request.Notes,
            WorkoutExercises = request.Exercises.Select(exerciseRequest =>
            new WorkoutExercise
            {
                ExerciseId = exerciseRequest.ExerciseId,
                Order = exerciseRequest.Order,
                Sets = exerciseRequest.Sets.Select(setRequest =>
                new Set
                {
                    SetNumber = setRequest.SetNumber,
                    Reps = setRequest.Reps,
                    Weight = setRequest.Weight,
                    Type = setRequest.SetType,
                    RPE = setRequest.RPE,
                    RestSeconds = setRequest.RestSeconds
                }).ToList()
            }).ToList()
        };

        await _workoutRepository.AddAsync(workout);

        try
        {
            await _workoutRepository.SaveChangesAsync();
        }
        catch (DuplicateEntityException)
        {
            // Two identical requests arrived at the same moment, and the other one was saved first.
            var winner = await _workoutRepository.GetByClientIdWithDetailsAsync(userId, request.ClientId);
            if (winner is null)
                throw;

            return MapToWorkoutResponse(winner);
        }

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

    // Someone else's workout gets exactly the same answer as a missing one,
    // so nobody can find out which workout ids exist.
    if (workout is null || workout.UserId != userId)
        throw new NotFoundException("Workout not found.");

    return MapToWorkoutResponse(workout);
}

    // mappers

    private static WorkoutResponse MapToWorkoutResponse(Workout workout) => new()
    {
        Id = workout.Id,
        ClientId = workout.ClientId,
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
