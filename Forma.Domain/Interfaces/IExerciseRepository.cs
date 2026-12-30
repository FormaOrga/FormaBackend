using Forma.Domain.Enums;
using Forma.Domain.Entities;

namespace Forma.Domain.Interfaces;

public interface IExerciseRepository
{
    Task<bool> AnyAsync();
    Task AddRangeAsync(IEnumerable<Exercise> exercises);
    Task SaveChangesAsync();
    Task<IEnumerable<Exercise>> GetAllAsync(Muscle? muscle = null);
    Task<Exercise?> GetByIdAsync(Guid id);
    Task<HashSet<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids);
}
