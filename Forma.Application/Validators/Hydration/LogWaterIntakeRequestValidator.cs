using FluentValidation;
using Forma.Application.DTOs.Hydration;

namespace Forma.Application.Validators.Hydration;

public class LogWaterIntakeRequestValidator : AbstractValidator<LogWaterIntakeRequest>
{
    public const double MaxAmountMl = 2000;

    public LogWaterIntakeRequestValidator()
    {
        RuleFor(x => x.AmountMl)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0 ml.")
            .LessThanOrEqualTo(MaxAmountMl)
            .WithMessage($"Amount cannot be more than {MaxAmountMl} ml.");

        RuleFor(x => x.LoggedAt)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Logged time is required.")
            .LessThanOrEqualTo(_ => DateTime.UtcNow)
            .WithMessage("Logged time cannot be in the future.");
    }
}
