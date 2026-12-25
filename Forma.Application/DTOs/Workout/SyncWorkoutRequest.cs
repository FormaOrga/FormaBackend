namespace Forma.Application.DTOs.Workout;

public class SyncWorkoutRequest
{
    public Guid ClientId { get; set; }
    public DateTime Date { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Notes { get; set; }
    public List<SyncExerciseRequest> Exercises { get; set; } = new();
}
