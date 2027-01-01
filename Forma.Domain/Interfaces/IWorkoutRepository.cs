using Forma.Domain.Entities;
using Forma.Domain.Models;

namespace Forma.Domain.Interfaces;

public interface IWorkoutRepository
{
    // Workout CRUD
    Task AddAsync(Workout workout);
    Task<Workout?> GetByIdAsync(Guid id);
    Task<Workout?> GetByIdWithDetailsAsync(Guid id);// include WorkoutExercises + Sets
    Task<(IReadOnlyList<WorkoutSummary> Workouts, int TotalCount)> GetByUserIdAsync(Guid userId, int page, int pageSize);
    Task<Workout?> GetLatestForDateAsync(Guid userId, DateTime fromUtc, DateTime toUtc);
    Task SaveChangesAsync();

    // WorkoutExercises
    Task AddWorkoutExerciseAsync(WorkoutExercise workoutExercise);
    Task<WorkoutExercise?> GetWorkoutExerciseAsync(Guid workoutId, Guid exerciseId);

    // Sets
    Task AddSetAsync(Set set);
    Task<int> GetSetCountAsync(Guid workoutExerciseId); // used to auto-assign SetNumber
    Task<Workout?> GetByClientIdWithDetailsAsync(Guid userId, Guid clientId);
    void RemoveWorkoutExercises(IEnumerable<WorkoutExercise> workoutExercises);
    // Deletes the workout (and its exercises and sets) when it belongs to the user. Returns false if nothing was deleted.
    Task<bool> DeleteAsync(Guid userId, Guid workoutId);
}