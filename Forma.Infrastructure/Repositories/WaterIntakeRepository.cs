using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Forma.Infrastructure.Repositories;

public class WaterIntakeRepository : IWaterIntakeRepository
{
    private readonly FormaDbContext _context;

    public WaterIntakeRepository(FormaDbContext context) => _context = context;

    public async Task AddAsync(WaterIntake waterIntake) => await _context.WaterIntakes.AddAsync(waterIntake);

    public async Task<double> GetTotalAmountMlAsync(Guid userId, DateTime fromUtc, DateTime toUtc) =>
        await _context.WaterIntakes
            .Where(w => w.UserId == userId && w.LoggedAt >= fromUtc && w.LoggedAt < toUtc)
            .SumAsync(w => w.AmountMl);

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
}
