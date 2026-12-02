using Forma.Domain.Interfaces;
using Forma.Domain.Entities;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Forma.Infrastructure.Repositories;

public class ExerciseRepository : IExerciseRepository
{
    private readonly FormaDbContext _context;

    public ExerciseRepository(FormaDbContext context) => _context = context;

    public async Task<bool> AnyAsync()
        => await _context.Exercises.AnyAsync();

    public async Task AddRangeAsync(IEnumerable<Exercise> exercises)
        => await _context.Exercises.AddRangeAsync(exercises);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();

    public async Task<IEnumerable<Exercise>> GetAllAsync()
        => await _context.Exercises
            .Include(e => e.MuscleInvolvements)
            .ToListAsync();

    public async Task<Exercise?> GetByIdAsync(Guid id)
        => await _context.Exercises
            .Include(e => e.MuscleInvolvements)
            .FirstOrDefaultAsync(e => e.Id == id);
}
