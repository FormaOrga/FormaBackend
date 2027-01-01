using Forma.Domain.Entities;

namespace Forma.Domain.Interfaces;

public interface IMealRepository
{
    Task AddAsync(Meal meal);
    Task<Meal?> GetByIdWithItemsAsync(Guid id);
    Task SaveChangesAsync();
}
