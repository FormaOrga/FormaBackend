using FluentValidation;
using Forma.Application.DTOs.Workout;
using static Forma.Application.Validators.DuplicateCheck;

namespace Forma.Application.Validators.Workout;

public class SyncExerciseRequestValidator : AbstractValidator<SyncExerciseRequest>
{
    public const int MaxOrder = 100;
    public const int MaxSets = 30;

    public SyncExerciseRequestValidator()
    {
        RuleFor(x => x.ExerciseId)
            .NotEmpty()
            .WithMessage("Exercise id is required.");

        RuleFor(x => x.Order)
            .InclusiveBetween(1, MaxOrder)
            .WithMessage($"Exercise order must be between 1 and {MaxOrder}.");

        RuleFor(x => x.Sets)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Each exercise must have at least one set.")
            .Must(sets => sets.Count <= MaxSets)
            .WithMessage($"An exercise can have at most {MaxSets} sets.")
            .Must(sets => !HasDuplicates(sets.Select(s => s.SetNumber)))
            .WithMessage(x => $"Set numbers must be unique within an exercise. Repeated: {Repeated(x.Sets.Select(s => s.SetNumber))}.");

        RuleForEach(x => x.Sets).SetValidator(new SyncSetRequestValidator());
    }
}