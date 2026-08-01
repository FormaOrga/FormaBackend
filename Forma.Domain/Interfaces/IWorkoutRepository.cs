using Forma.Domain.Entities;

namespace Forma.Domain.Interfaces;

public interface IWorkoutRepository
{
    // Workout CRUD
    Task addAsync(Workout workout);
    Task<Workout?> GetByIdAsync(Guid id);
    Task<Workout?> GetByIdWithDetailsAsync(Guid id);// include WorkoutExercises + Sets
    Task<IEnumerable<Workout>> GetByUserIdAsync(Guid userId, int page, int pageSize);
    Task SaveChangesAsync();

    // WorkoutExercises
    Task AddWorkoutExerciseAsync(WorkoutExercise workoutExercise);
    Task<WorkoutExercise?> GetWorkoutExerciseAsync(Guid workoutId, Guid exerciseId);

    // Sets
    Task addSetAsync(Set set);
    Task<int> GetSetCountAsync(Guid workoutExerciseId); // used to auto-assign SetNumber
}