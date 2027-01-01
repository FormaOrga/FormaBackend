using Forma.Application.DTOs.Hydration;
using Forma.Application.Interfaces;
using Forma.Application.Validators.Hydration;
using Forma.Domain.Entities;
using Forma.Domain.Interfaces;

namespace Forma.Application.Services;

public class HydrationService : IHydrationService
{
    private readonly IWaterIntakeRepository _waterIntakes;

    public HydrationService(IWaterIntakeRepository waterIntakes) => _waterIntakes = waterIntakes;

    public double CalculateDailyTargetMl(User user, Workout? todaysWorkout)
    {
        double baseTarget = user.Weight * 35;

        if (todaysWorkout?.DurationMinutes is double minutes)
        {
            double hours = minutes / 60.0;
            double extraPerHour = 500;
            baseTarget += hours * extraPerHour;
        }

        return baseTarget;
    }

    public async Task<WaterIntakeResponse> LogWaterIntakeAsync(Guid userId, LogWaterIntakeRequest request)
    {
        if (request.AmountMl <= 0 || request.AmountMl > LogWaterIntakeRequestValidator.MaxAmountMl)
            throw new ArgumentException($"Amount must be greater than 0 and at most {LogWaterIntakeRequestValidator.MaxAmountMl} ml.");
        if (request.LoggedAt == default)
            throw new ArgumentException("Logged time is required.");
        if (request.LoggedAt > DateTime.UtcNow)
            throw new ArgumentException("Logged time cannot be in the future.");

        var intake = new WaterIntake
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AmountMl = request.AmountMl,
            LoggedAt = request.LoggedAt
        };

        await _waterIntakes.AddAsync(intake);
        await _waterIntakes.SaveChangesAsync();

        return new WaterIntakeResponse
        {
            Id = intake.Id,
            UserId = intake.UserId,
            AmountMl = intake.AmountMl,
            LoggedAt = intake.LoggedAt
        };
    }
}
