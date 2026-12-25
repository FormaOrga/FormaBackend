using FluentValidation;
using Forma.Application.DTOs.Workout;

namespace Forma.Application.Validators.Workout;

public class SyncWorkoutRequestValidator : AbstractValidator<SyncWorkoutRequest>
{
    public SyncWorkoutRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty()
            .WithMessage("Client id is required.");

        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Workout date is required.")
            .LessThanOrEqualTo(_ => DateTime.UtcNow)
            .WithMessage("Workout date cannot be in the future.");

        RuleFor(x => x.StartTime)
            .NotEmpty()
            .WithMessage("Start time is required.");

        RuleFor(x => x.EndTime)
            .NotEmpty()
            .WithMessage("End time is required.")
            .GreaterThan(x => x.StartTime)
            .WithMessage("End time must be after start time.");

        RuleFor(x => x.Exercises)
            .NotEmpty()
            .WithMessage("A workout must have at least one exercise.");

        RuleForEach(x => x.Exercises).SetValidator(new SyncExerciseRequestValidator());
    }
}
