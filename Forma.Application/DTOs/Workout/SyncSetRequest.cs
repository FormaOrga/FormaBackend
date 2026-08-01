using Forma.Domain.Enums;

namespace Forma.Application.DTOs.Workout;

public class SyncSetRequest
{
    public int SetNumber { get; set; }
    public int Reps { get; set; }
    public double Weight { get; set; }
    public SetType SetType { get; set; } = SetType.Normal;
    public double? RPE { get; set; }
    public int? RestSeconds { get; set; }
}
