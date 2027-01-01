using Forma.Domain.Entities;

namespace Forma.Domain.Interfaces;

public interface IMealRepository
{
    Task AddAsync(Meal meal);
    Task<Meal?> GetByIdWithItemsAsync(Guid id);
    Task<IReadOnlyList<Meal>> GetByUserIdAndDateAsync(Guid userId, DateTime fromUtc, DateTime toUtc);
    Task SaveChangesAsync();
}
