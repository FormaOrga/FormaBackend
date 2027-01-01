using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;

namespace Forma.Infrastructure.Repositories;

public class WaterIntakeRepository : IWaterIntakeRepository
{
    private readonly FormaDbContext _context;

    public WaterIntakeRepository(FormaDbContext context) => _context = context;

    public async Task AddAsync(WaterIntake waterIntake) => await _context.WaterIntakes.AddAsync(waterIntake);

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();
}
