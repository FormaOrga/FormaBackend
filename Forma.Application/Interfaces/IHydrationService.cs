namespace Forma.Application.Interfaces;

using Forma.Domain.Entities;

public interface IHydrationService
{
    double CalculateDailyTargetMl(User user, Workout? todaysWorkout);
}
