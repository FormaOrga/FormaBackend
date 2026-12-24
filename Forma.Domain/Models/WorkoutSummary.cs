namespace Forma.Domain.Models;

public class WorkoutSummary
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string? Notes { get; set; }
    public int TotalExercises { get; set; }
    public int TotalSets { get; set; }

    public double? DurationMinutes => EndTime.HasValue
        ? (EndTime.Value - StartTime).TotalMinutes
        : null;
}