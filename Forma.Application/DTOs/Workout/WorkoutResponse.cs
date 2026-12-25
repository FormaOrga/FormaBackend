using Forma.Domain.Entities;

namespace Forma.Application.DTOs.Workout;

public class WorkoutResponse
{
    public Guid? ClientId { get; set; }
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public double? DurationMinutes { get; set; }
    public string? Notes { get; set;}
    public List<WorkoutExerciseResponse> Exercises { get; set; } = new();
}
