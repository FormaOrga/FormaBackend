
using FluentValidation;
using Forma.Application.DTOs.Workout;

namespace Forma.Application.Validators.Workout;

public class SyncSetRequestValidator : AbstractValidator<SyncSetRequest>
{
    public SyncSetRequestValidator()
    {
        RuleFor(x => x.SetNumber)
            .GreaterThan(0)
            .WithMessage("Set number must be greater than 0.");

        RuleFor(x => x.Reps)
            .GreaterThan(0)
            .WithMessage("Reps must be greater than 0.");

        RuleFor(x => x.Weight)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Weight cannot be negative.");

        RuleFor(x => x.RPE)
            .InclusiveBetween(1, 10)
            .When(x => x.RPE.HasValue)
            .WithMessage("RPE must be between 1 and 10.");

        RuleFor(x => x.RestSeconds)
            .GreaterThanOrEqualTo(0)
            .When(x => x.RestSeconds.HasValue)
            .WithMessage("Rest seconds cannot be negative.");

        RuleFor(x => x.SetType)
            .IsInEnum()
            .WithMessage("Invalid set type.");
    }
}
