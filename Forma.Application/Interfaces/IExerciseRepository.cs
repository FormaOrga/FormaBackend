using Forma.Domain.Entities;

namespace Forma.Application.Interfaces;

public interface IExerciseRepository
{
    Task<bool> AnyAsync();
    Task AddRangeAsync(IEnumerable<Exercise> exercises);
    Task SaveChangesAsync();
    Task<IEnumerable<Exercise>> GetAllAsync();
    Task<Exercise?> GetByIdAsync(Guid id);
}
