using Forma.Application.DTOs.Hydration;
using Forma.Domain.Entities;

namespace Forma.Application.Interfaces;

public interface IHydrationService
{
    double CalculateDailyTargetMl(User user, Workout? todaysWorkout);
    Task<WaterIntakeResponse> LogWaterIntakeAsync(Guid userId, LogWaterIntakeRequest request);
    Task<HydrationTodayResponse> GetTodayAsync(Guid userId);
}
