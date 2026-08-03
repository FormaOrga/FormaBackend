using Forma.Domain.Enums;

namespace Forma.Application.DTOs.Workout;

public class SetResponse
{
    public Guid Id { get; set; }
    public int SetNumber { get; set; }
    public int Reps { get; set; }
    public double Weight { get; set; }
    public SetType Type { get; set; }
    public double? RPE { get; set; }
    public int? RestSeconds { get; set; }
}
