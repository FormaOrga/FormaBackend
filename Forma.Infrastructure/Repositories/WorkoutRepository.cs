using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Forma.Infrastructure.Repositories;

public class WorkoutRepository : IWorkoutRepository
{
    private readonly FormaDbContext _context;

    public WorkoutRepository(FormaDbContext context) => _context = context;

    public async Task AddAsync(Workout workout)
    {
        await _context.Workouts.AddAsync(workout);
    }

    public async Task<Workout?> GetByIdAsync(Guid id)
    {
        return await _context.Workouts.FindAsync(id);
    }

    public async Task<Workout?> GetByIdWithDetailsAsync(Guid id)
    {
        return await _context.Workouts
            .Include(w => w.WorkoutExercises)
                .ThenInclude(we => we.Exercise)
            .Include(w => w.WorkoutExercises)
                .ThenInclude(we => we.Sets)
            .FirstOrDefaultAsync(w => w.Id == id);
    }

    public async Task<(IEnumerable<Workout> Workouts, int totalCount)> GetByUserIdAsync(
            Guid userId, int page, int pageSize
        )
    {
        var query = _context.Workouts
            .Where(w => w.UserId == userId)
            .Include(w => w.WorkoutExercises)
                .ThenInclude(we => we.Sets)
            .OrderByDescending(w => w.Date);

        var totalCount = await query.CountAsync();

        var workouts = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (workouts, totalCount);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task AddWorkoutExerciseAsync(WorkoutExercise workoutExercies)
    {
        await _context.WorkoutExercises.AddAsync(workoutExercies);
    }

    public async Task<WorkoutExercise?> GetWorkoutExerciseAsync(Guid workoutId, Guid exerciseId)
    {
        return await _context.WorkoutExercises
            .FirstOrDefaultAsync(we => we.WorkoutId == workoutId && we.ExerciseId == exerciseId);
    }

    public async Task AddSetAsync(Set set)
    {
        await _context.Sets.AddAsync(set);
    }

    public async Task<int> GetSetCountAsync(Guid workoutExerciseId)
    {
        return await _context.Sets
            .CountAsync(s => s.WorkoutExerciseId == workoutExerciseId);
    }
}
