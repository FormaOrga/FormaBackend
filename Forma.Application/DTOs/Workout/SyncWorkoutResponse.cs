namespace Forma.Application.DTOs.Workout;

public class SyncWorkoutResponse
{
    public DateTime Date { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Notes { get; set; }
    public List<SyncExerciseRequest> Exercises { get; set; } = new();
}
