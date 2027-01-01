using FluentValidation;
using Forma.Application.DTOs.Meal;
using Forma.Domain.Enums;

namespace Forma.Application.Validators.Meal;

public class CreateMealRequestValidator : AbstractValidator<CreateMealRequest>
{
    public const int MaxFoods = 50;
    public const int MaxNotesLength = 2000;

    public CreateMealRequestValidator()
    {
        RuleFor(x => x.Type)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("Meal type is required.")
            .Must(type => type.HasValue && Enum.IsDefined(typeof(MealType), type.Value))
            .WithMessage("Unknown meal type.");

        RuleFor(x => x.LoggedAt)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Meal date and time are required.")
            .LessThanOrEqualTo(_ => DateTime.UtcNow)
            .WithMessage("Meal date cannot be in the future.");

        RuleFor(x => x.Notes)
            .MaximumLength(MaxNotesLength)
            .WithMessage($"Notes cannot be longer than {MaxNotesLength} characters.");

        RuleFor(x => x.Foods)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("A meal must contain at least one food item.")
            .Must(foods => foods.Count <= MaxFoods)
            .WithMessage($"A meal can contain at most {MaxFoods} food items.");

        RuleForEach(x => x.Foods).SetValidator(new CreateMealFoodRequestValidator());
    }
}
