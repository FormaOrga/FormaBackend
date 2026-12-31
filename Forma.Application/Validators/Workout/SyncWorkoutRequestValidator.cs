using FluentValidation;
using Forma.Application.DTOs.Workout;

namespace Forma.Application.Validators.Workout;

public class SyncWorkoutRequestValidator : WorkoutBodyRequestValidator<SyncWorkoutRequest>
{
    public SyncWorkoutRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty()
            .WithMessage("Client id is required.");
    }
}