using Forma.Domain.Entities;

namespace Forma.Domain.Interfaces;

public interface IFoodItemRepository
{
    Task<bool> AnyAsync();
    Task AddRangeAsync(IEnumerable<FoodItem> foodItems);
    Task SaveChangesAsync();
    Task<HashSet<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids);
}
