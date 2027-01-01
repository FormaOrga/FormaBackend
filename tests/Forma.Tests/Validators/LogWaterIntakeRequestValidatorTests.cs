using FluentValidation.TestHelper;
using Forma.Application.DTOs.Hydration;
using Forma.Application.Validators.Hydration;

namespace Forma.Tests.Validators;

public class LogWaterIntakeRequestValidatorTests
{
    private readonly LogWaterIntakeRequestValidator _validator = new();

    private static LogWaterIntakeRequest ValidRequest() => new()
    {
        AmountMl = 250,
        LoggedAt = DateTime.UtcNow.AddMinutes(-5)
    };

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-500)]
    [InlineData(double.MaxValue)]
    public async Task AmountMl_IsInvalid_WhenZeroNegativeOrTooLarge(double amountMl)
    {
        var request = ValidRequest();
        request.AmountMl = amountMl;

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.AmountMl);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(250)]
    [InlineData(LogWaterIntakeRequestValidator.MaxAmountMl)]
    public async Task AmountMl_IsValid_WhenPositiveAndWithinLimit(double amountMl)
    {
        var request = ValidRequest();
        request.AmountMl = amountMl;

        var result = await _validator.TestValidateAsync(request);

        result.ShouldNotHaveValidationErrorFor(x => x.AmountMl);
    }

    [Fact]
    public async Task LoggedAt_IsInvalid_WhenMissingOrInTheFuture()
    {
        var missing = ValidRequest();
        missing.LoggedAt = default;
        var future = ValidRequest();
        future.LoggedAt = DateTime.UtcNow.AddHours(1);

        (await _validator.TestValidateAsync(missing)).ShouldHaveValidationErrorFor(x => x.LoggedAt);
        (await _validator.TestValidateAsync(future)).ShouldHaveValidationErrorFor(x => x.LoggedAt);
    }
}
