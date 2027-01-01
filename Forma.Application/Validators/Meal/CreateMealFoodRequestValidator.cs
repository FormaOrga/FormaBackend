using FluentValidation;
using Forma.Application.DTOs.Meal;

namespace Forma.Application.Validators.Meal;

public class CreateMealFoodRequestValidator : AbstractValidator<CreateMealFoodRequest>
{
    public const double MaxQuantityGrams = 5000;

    public CreateMealFoodRequestValidator()
    {
        RuleFor(x => x.FoodItemId)
            .NotEmpty()
            .WithMessage("Food item id is required.");

        RuleFor(x => x.QuantityGrams)
            .GreaterThan(0)
            .WithMessage("Quantity must be greater than 0 grams.")
            .LessThanOrEqualTo(MaxQuantityGrams)
            .WithMessage($"Quantity cannot be more than {MaxQuantityGrams} grams per food item.");
    }
}
