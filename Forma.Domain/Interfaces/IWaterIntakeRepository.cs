using Forma.Domain.Entities;

namespace Forma.Domain.Interfaces;

public interface IWaterIntakeRepository
{
    Task AddAsync(WaterIntake waterIntake);
    Task<double> GetTotalAmountMlAsync(Guid userId, DateTime fromUtc, DateTime toUtc);
    Task SaveChangesAsync();
}
