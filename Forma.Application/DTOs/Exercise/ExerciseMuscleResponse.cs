using Forma.Domain.Enums;

namespace Forma.Application.DTOs.Exercise;

public class ExerciseMuscleResponse
{
    public Muscle Muscle { get; set; }
    public string MuscleName { get; set; } = string.Empty;
    public double PercentageContribution { get; set; }
}