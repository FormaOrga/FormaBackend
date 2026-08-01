using FluentValidation;
using Forma.Application.DTOs.Workout;

namespace Forma.Application.Validators.Workout;

public class SyncExerciseRequestValidator : AbstractValidator<SyncExerciseRequest>
{
    public SyncExerciseRequestValidator()
    {
        RuleFor(x => x.ExerciseId)
            .NotEmpty()
            .WithMessage("Exercise ID is required.");

        RuleFor(x => x.Order)
            .GreaterThan(0)
            .WithMessage("Exercise order must be greater than 0.");

        RuleFor(x => x.Sets)
            .NotEmpty()
            .WithMessage("Each exercise must have at least one set.");

        RuleForEach(x => x.Sets).SetValidator(new SyncSetRequestValidator());
    }
}
