namespace Forma.Application.DTOs.Workout;

public class SyncWorkoutRequest : WorkoutBodyRequest
{
    public Guid ClientId { get; set; }
}
