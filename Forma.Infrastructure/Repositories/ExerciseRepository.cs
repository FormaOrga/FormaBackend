using Forma.Domain.Interfaces;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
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

    public async Task<IEnumerable<Exercise>> GetAllAsync(Muscle? muscle = null)
    {        
        IQueryable<Exercise> query = _context.Exercises.Include(e => e.MuscleInvolvements);

        if (muscle is not null)
            query = query.Where(e => e.MuscleInvolvements.Any(m => m.Muscle == muscle));

        return await query.OrderBy(e => e.Name).ToListAsync();
    }

    public async Task<Exercise?> GetByIdAsync(Guid id)
        => await _context.Exercises
            .Include(e => e.MuscleInvolvements)
            .FirstOrDefaultAsync(e => e.Id == id);

    public async Task<HashSet<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids)
    {
        var wanted = ids.Distinct().ToList();

        var existing = await _context.Exercises
            .Where(e => wanted.Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync();

        return existing.ToHashSet();
    }
}
