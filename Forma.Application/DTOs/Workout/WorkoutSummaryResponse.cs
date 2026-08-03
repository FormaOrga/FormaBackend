namespace Forma.Application.DTOs.Workout;

public class WorkoutSummaryResponse
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public double? DurationMinutes { get; set; }
    public string? Notes { get; set; }
    public int TotalExercises { get; set; }
    public int TotalSets { get; set; }
}
