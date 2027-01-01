using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using Forma.Domain.Models;
using Forma.Domain.Exceptions;
using Forma.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Forma.Infrastructure.Repositories;

public class WorkoutRepository : IWorkoutRepository
{
    private readonly FormaDbContext _context;

    public WorkoutRepository(FormaDbContext context) => _context = context;

    public async Task<Workout?> GetByClientIdWithDetailsAsync(Guid userId, Guid clientId)
    {
        return await _context.Workouts
            .Include(w => w.WorkoutExercises)
                .ThenInclude(we => we.Exercise)
            .Include(w => w.WorkoutExercises)
                .ThenInclude(we => we.Sets)
            .FirstOrDefaultAsync(w => w.UserId == userId && w.ClientId == clientId);
    }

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

    public async Task<(IReadOnlyList<WorkoutSummary> Workouts, int TotalCount)> GetByUserIdAsync(
        Guid userId, int page, int pageSize)
    {
        var query = _context.Workouts.Where(w => w.UserId == userId);

        var totalCount = await query.CountAsync();

        var workouts = await query
            .OrderByDescending(w => w.Date)
            .ThenByDescending(w => w.StartTime)
            .ThenByDescending(w => w.Id)   // makes the order stable, so paging never repeats or skips a workout
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(w => new WorkoutSummary
            {
                Id = w.Id,
                Date = w.Date,
                StartTime = w.StartTime,
                EndTime = w.EndTime,
                Notes = w.Notes,
                TotalExercises = w.WorkoutExercises.Count,
                TotalSets = w.WorkoutExercises.Sum(we => we.Sets.Count)
            })
            .ToListAsync();

        return (workouts, totalCount);
    }

    public async Task<Workout?> GetLatestForDateAsync(Guid userId, DateTime fromUtc, DateTime toUtc) =>
        await _context.Workouts
            .Where(w => w.UserId == userId && w.Date >= fromUtc && w.Date < toUtc && w.EndTime != null)
            .OrderByDescending(w => w.StartTime)
            .ThenByDescending(w => w.Id)
            .FirstOrDefaultAsync();

    public async Task SaveChangesAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Forget the workout that failed to save, so the context can be used for a new query.
            _context.ChangeTracker.Clear();
            throw new DuplicateEntityException("A workout with this client id already exists.", ex);
        }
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

    public void RemoveWorkoutExercises(IEnumerable<WorkoutExercise> workoutExercises)
    {
        // Their sets are deleted with them (cascade).
        _context.WorkoutExercises.RemoveRange(workoutExercises);
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid workoutId)
    {
        // One statement. The exercises and sets are removed by the database (ON DELETE CASCADE).
        var deleted = await _context.Workouts
            .Where(w => w.Id == workoutId && w.UserId == userId)
            .ExecuteDeleteAsync();

        return deleted > 0;
    }
}
