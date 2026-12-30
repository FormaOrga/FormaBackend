using FluentValidation;
using Forma.Application.DTOs.Workout;

namespace Forma.Application.Validators.Workout;

public class SyncSetRequestValidator : AbstractValidator<SyncSetRequest>
{
    public const int MaxSetNumber = 100;
    public const int MaxReps = 1000;
    public const double MaxWeight = 1000;   // kilograms
    public const int MaxRestSeconds = 3600;

    public SyncSetRequestValidator()
    {
        RuleFor(x => x.SetNumber)
            .InclusiveBetween(1, MaxSetNumber)
            .WithMessage($"Set number must be between 1 and {MaxSetNumber}.");

        RuleFor(x => x.Reps)
            .InclusiveBetween(1, MaxReps)
            .WithMessage($"Reps must be between 1 and {MaxReps}.");

        RuleFor(x => x.Weight)
            .InclusiveBetween(0, MaxWeight)
            .WithMessage($"Weight must be between 0 and {MaxWeight}.");

        RuleFor(x => x.RPE)
            .InclusiveBetween(1, 10)
            .WithMessage("RPE must be between 1 and 10.");

        RuleFor(x => x.RestSeconds)
            .InclusiveBetween(0, MaxRestSeconds)
            .WithMessage($"Rest time must be between 0 and {MaxRestSeconds} seconds.");

        RuleFor(x => x.SetType)
            .IsInEnum()
            .WithMessage("Set type is not valid.");
    }
}