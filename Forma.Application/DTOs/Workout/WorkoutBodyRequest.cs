namespace Forma.Application.DTOs.Workout;

// The part of a workout that both creating and updating send.
public abstract class WorkoutBodyRequest
{
    public DateTime Date { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Notes { get; set; }
    public List<SyncExerciseRequest> Exercises { get; set; } = new();
}