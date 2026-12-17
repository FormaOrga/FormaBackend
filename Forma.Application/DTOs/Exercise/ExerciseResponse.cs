using Forma.Domain.Enums;

namespace Forma.Application.DTOs.Exercise;

public class ExerciseResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Equipment { get; set; } = string.Empty;
    public string Difficulty { get; set; } = string.Empty;
    public List<ExerciseMuscleResponse> Muscles { get; set; } = new();
}