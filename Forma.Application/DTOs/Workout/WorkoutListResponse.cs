namespace Forma.Application.DTOs.Workout;

public class WorkoutListResponse
{
    public List<WorkoutSummaryResponse> Workouts { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
