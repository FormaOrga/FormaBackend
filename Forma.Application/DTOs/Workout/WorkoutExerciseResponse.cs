namespace Forma.Application.DTOs.Workout;

public class WorkoutExerciseResponse
{
    public Guid Id { get; set; }
    public Guid ExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public int Order { get; set; }
    public List<SetResponse> Sets { get; set; } = new();
}
