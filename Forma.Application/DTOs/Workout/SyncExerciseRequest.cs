namespace Forma.Application.DTOs.Workout;

public class SyncExerciseRequest
{
    public Guid ExerciseId { get; set; }
    public int Order { get; set; }
    public List<SyncSetRequest> Sets { get; set; } = new();
}
