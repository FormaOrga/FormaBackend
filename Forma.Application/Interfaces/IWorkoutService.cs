using Forma.Application.DTOs.Workout;

namespace Forma.Application.Interfaces;

public interface IWorkoutService
{
    Task<WorkoutResponse> SyncWorkoutAsync(Guid userId, SyncWorkoutRequest request);
    Task<WorkoutListResponse> GetWorkoutsAsync(Guid userId, int page, int pageSize);
    Task<WorkoutResponse> GetWorkoutByIdAsync(Guid userId, Guid workoutId);
    Task<WorkoutResponse> UpdateWorkoutAsync(Guid userId, Guid workoutId, UpdateWorkoutRequest request);
    Task DeleteWorkoutAsync(Guid userId, Guid workoutId);
}
