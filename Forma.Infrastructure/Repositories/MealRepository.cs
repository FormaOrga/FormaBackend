using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Forma.Infrastructure.Repositories;

public class MealRepository : IMealRepository
{
    private readonly FormaDbContext _context;

    public MealRepository(FormaDbContext context) => _context = context;

    public async Task AddAsync(Meal meal) => await _context.Meals.AddAsync(meal);

    public async Task<Meal?> GetByIdWithItemsAsync(Guid id) =>
        await _context.Meals
            .Include(m => m.MealFoodItems)
            .ThenInclude(i => i.FoodItem)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task<IReadOnlyList<Meal>> GetByUserIdAndDateAsync(Guid userId, DateTime fromUtc, DateTime toUtc) =>
        await _context.Meals
            .AsNoTracking()
            .Include(m => m.MealFoodItems)
            .ThenInclude(i => i.FoodItem)
            .Where(m => m.UserId == userId && m.LoggedAt >= fromUtc && m.LoggedAt < toUtc)
            .OrderBy(m => m.LoggedAt)
            .ThenBy(m => m.Type)
            .ThenBy(m => m.Id)
            .ToListAsync();

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
}
