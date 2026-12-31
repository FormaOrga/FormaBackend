using FluentValidation;
using Forma.Application.DTOs.Workout;
using static Forma.Application.Validators.DuplicateCheck;

namespace Forma.Application.Validators.Workout;

// The rules that apply whenever a workout is created or replaced.
public abstract class WorkoutBodyRequestValidator<T> : AbstractValidator<T> where T : WorkoutBodyRequest
{
    public const int MaxExercises = 30;
    public const int MaxNotesLength = 2000;
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(24);

    protected WorkoutBodyRequestValidator()
    {
        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Workout date is required.")
            .LessThanOrEqualTo(_ => DateTime.UtcNow)
            .WithMessage("Workout date cannot be in the future.");

        RuleFor(x => x.StartTime)
            .NotEmpty()
            .WithMessage("Start time is required.");

        RuleFor(x => x.EndTime)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("End time is required.")
            .GreaterThan(x => x.StartTime)
            .WithMessage("End time must be after start time.")
            .Must((x, endTime) => endTime - x.StartTime <= MaxDuration)
            .WithMessage("A workout cannot be longer than 24 hours.");

        RuleFor(x => x.Notes)
            .MaximumLength(MaxNotesLength)
            .WithMessage($"Notes cannot be longer than {MaxNotesLength} characters.");

        RuleFor(x => x.Exercises)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("A workout must have at least one exercise.")
            .Must(exercises => exercises.Count <= MaxExercises)
            .WithMessage($"A workout can have at most {MaxExercises} exercises.")
            .Must(exercises => !HasDuplicates(exercises.Select(e => e.ExerciseId)))
            .WithMessage(x => $"Each exercise can appear only once in a workout. Repeated exercise ids: {Repeated(x.Exercises.Select(e => e.ExerciseId))}.")
            .Must(exercises => !HasDuplicates(exercises.Select(e => e.Order)))
            .WithMessage(x => $"Exercise order values must be unique. Repeated: {Repeated(x.Exercises.Select(e => e.Order))}.");

        RuleForEach(x => x.Exercises).SetValidator(new SyncExerciseRequestValidator());
    }
}