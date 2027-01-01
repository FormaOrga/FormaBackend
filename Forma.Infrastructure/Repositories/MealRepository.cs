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

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
}
