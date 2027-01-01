using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Forma.Infrastructure.Repositories;

public class FoodItemRepository : IFoodItemRepository
{
    private readonly FormaDbContext _context;

    public FoodItemRepository(FormaDbContext context) => _context = context;

    public async Task<bool> AnyAsync()
        => await _context.FoodItems.AnyAsync();

    public async Task AddRangeAsync(IEnumerable<FoodItem> foodItems)
        => await _context.FoodItems.AddRangeAsync(foodItems);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();

    public async Task<HashSet<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids)
    {
        var wanted = ids.Distinct().ToList();

        var existing = await _context.FoodItems
            .Where(f => wanted.Contains(f.Id))
            .Select(f => f.Id)
            .ToListAsync();

        return existing.ToHashSet();
    }
}
