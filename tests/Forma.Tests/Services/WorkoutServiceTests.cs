using Forma.Application.DTOs.Workout;
using Forma.Application.Exceptions;
using Forma.Application.Services;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;
using Forma.Domain.Models;
using Forma.Domain.Exceptions;
using NSubstitute; // For mocking dependencies
using NSubstitute.ExceptionExtensions;

namespace Forma.Tests.Services;

public class WorkoutServiceTests
{
    // Dependencies for the WorkoutService
    private readonly IWorkoutRepository _workouts = Substitute.For<IWorkoutRepository>();
    private readonly IExerciseRepository _exercises = Substitute.For<IExerciseRepository>();
    private readonly WorkoutService _sut;

    public WorkoutServiceTests() => _sut = new WorkoutService(_workouts, _exercises);

    private static SyncWorkoutRequest CreateRequest(Guid exerciseId) => new()
    {
        ClientId = Guid.NewGuid(),
        Date = new DateTime(2026, 11, 20),
        StartTime = new DateTime(2026, 11, 20, 16, 0, 0),
        EndTime = new DateTime(2026, 11, 20, 17, 0, 0),
        Notes = "Felt strong",
        Exercises =
        {
            new SyncExerciseRequest
            {
                ExerciseId = exerciseId,
                Order = 1,
                Sets =
                    {
                        new SyncSetRequest { SetNumber = 1, Reps = 12, Weight = 40, SetType = SetType.WarmUp },
                        new SyncSetRequest { SetNumber = 2, Reps = 8, Weight = 80, SetType = SetType.Normal, RPE = 8.5 }
                    }
            }
        }
    };

    private static Workout CreateSavedWorkout(Guid userId, Guid exerciseId)
    {
        var workoutId = Guid.NewGuid();
        var exercise = new Exercise { Id = exerciseId, Name = "Barbell Bench Press" };

        return new Workout
        {
            Id = workoutId,
            UserId = userId,
            Date = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc),
            StartTime = new DateTime(2026, 11, 20, 16, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 11, 20, 17, 0, 0, DateTimeKind.Utc),
            WorkoutExercises = new List<WorkoutExercise>
            {
                new ()
                {
                    Id = Guid.NewGuid(), WorkoutId = workoutId, ExerciseId = exerciseId, Exercise = exercise, Order = 2,
                    Sets = new List<Set> { new() { SetNumber = 1, Reps = 10, Weight = 50} }
                },
                new()
                {
                    Id = Guid.NewGuid(), WorkoutId = workoutId, ExerciseId = exerciseId, Exercise = exercise, Order = 1,
                    Sets = new List<Set>
                    {
                        new() { SetNumber = 2, Reps = 8, Weight = 80 },
                        new() { SetNumber = 1, Reps = 12, Weight = 40}
                    }
                }
            }
        };
    }

    [Fact]
    public async Task SyncWorkoutAsync_ThrowsNotFound_AndSavesNothing_WhenExerciseDoesNotExist()
    {
        var exerciseId = Guid.NewGuid();
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid>());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.SyncWorkoutAsync(Guid.NewGuid(), CreateRequest(exerciseId)));

        await _workouts.DidNotReceive().AddAsync(Arg.Any<Workout>());
        await _workouts.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task SyncWorkoutAsync_SavesWorkoutForTheGivenUser_WhenExercisesExist()
    {
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid> { exerciseId });
        _workouts.GetByIdWithDetailsAsync(Arg.Any<Guid>()).Returns(CreateSavedWorkout(userId, exerciseId));

        await _sut.SyncWorkoutAsync(userId, CreateRequest(exerciseId));

        await _workouts.Received(1).AddAsync(Arg.Is<Workout>(w =>
            w.UserId == userId &&
            w.Date.Kind == DateTimeKind.Utc &&
            w.StartTime.Kind == DateTimeKind.Utc &&
            w.WorkoutExercises.Count == 1 &&
            w.WorkoutExercises.First().ExerciseId == exerciseId &&
            w.WorkoutExercises.First().Sets.Count == 2));
        await _workouts.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task SyncWorkoutAsync_ReturnsExercisesAndSetsInOrder()
    {
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid> { exerciseId });
        _workouts.GetByIdWithDetailsAsync(Arg.Any<Guid>()).Returns(CreateSavedWorkout(userId, exerciseId));

        var result = await _sut.SyncWorkoutAsync(userId, CreateRequest(exerciseId));

        Assert.Equal(new[] { 1, 2 }, result.Exercises.Select(e => e.Order));
        Assert.Equal(new[] { 1, 2 }, result.Exercises[0].Sets.Select(s => s.SetNumber));
        Assert.Equal("Barbell Bench Press", result.Exercises[0].ExerciseName);
        Assert.Equal(60.0, Convert.ToDouble(result.DurationMinutes));
    }

    // ---------- GetWorkoutByIdAsync ----------

    [Fact]
    public async Task GetWorkoutByIdAsync_ThrowsNotFound_WhenWorkoutDoesNotExist()
    {
        var workoutId = Guid.NewGuid();
        _workouts.GetByIdWithDetailsAsync(workoutId).Returns((Workout?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.GetWorkoutByIdAsync(Guid.NewGuid(), workoutId));
    }

    [Fact]
    public async Task GetWorkoutByIdAsync_ThrowsNotFound_WhenWorkoutBelongsToAnotherUser()
    {
        var ownerId = Guid.NewGuid();
        var workout = CreateSavedWorkout(ownerId, Guid.NewGuid());
        _workouts.GetByIdWithDetailsAsync(workout.Id).Returns(workout);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.GetWorkoutByIdAsync(Guid.NewGuid(), workout.Id));
    }

    [Fact]
    public async Task GetWorkoutByIdAsync_GivesTheSameMessage_ForAMissingWorkoutAndAnotherUsersWorkout()
    {
        var workout = CreateSavedWorkout(Guid.NewGuid(), Guid.NewGuid());
        var missingId = Guid.NewGuid();
        _workouts.GetByIdWithDetailsAsync(workout.Id).Returns(workout);
        _workouts.GetByIdWithDetailsAsync(missingId).Returns((Workout?)null);
        var stranger = Guid.NewGuid();

        var forAnotherUsersWorkout = await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.GetWorkoutByIdAsync(stranger, workout.Id));
        var forAMissingWorkout = await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.GetWorkoutByIdAsync(stranger, missingId));

        Assert.Equal(forAMissingWorkout.Message, forAnotherUsersWorkout.Message);
    }

    [Fact]
    public async Task GetWorkoutByIdAsync_ReturnsWorkout_WhenUserIsTheOwner()
    {
        var ownerId = Guid.NewGuid();
        var workout = CreateSavedWorkout(ownerId, Guid.NewGuid());
        _workouts.GetByIdWithDetailsAsync(workout.Id).Returns(workout);

        var result = await _sut.GetWorkoutByIdAsync(ownerId, workout.Id);

        Assert.Equal(workout.Id, result.Id);
        Assert.Equal(2, result.Exercises.Count);
    }

    // ---------- GetWorkoutsAsync ----------

    [Fact]
    public async Task GetWorkoutsAsync_MapsSummariesAndPaging()
    {
        var userId = Guid.NewGuid();
        var summary = new WorkoutSummary
        {
            Id = Guid.NewGuid(),
            Date = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc),
            StartTime = new DateTime(2026, 11, 20, 16, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 11, 20, 17, 0, 0, DateTimeKind.Utc),
            TotalExercises = 2,
            TotalSets = 3
        };
        _workouts.GetByUserIdAsync(userId, 2, 10)
            .Returns(((IReadOnlyList<WorkoutSummary>)new List<WorkoutSummary> { summary }, 11));

        var result = await _sut.GetWorkoutsAsync(userId, 2, 10);

        var item = Assert.Single(result.Workouts);
        Assert.Equal(summary.Id, item.Id);
        Assert.Equal(2, item.TotalExercises);
        Assert.Equal(3, item.TotalSets);
        Assert.Equal(60.0, Convert.ToDouble(item.DurationMinutes));
        Assert.Equal(11, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(2, result.TotalPages);   // 11 workouts at 10 per page
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    [InlineData(1, 51)]
    [InlineData(int.MaxValue, 10)]
    public async Task GetWorkoutsAsync_ThrowsArgumentException_WhenPagingIsInvalid(int page, int pageSize)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.GetWorkoutsAsync(Guid.NewGuid(), page, pageSize));

        await _workouts.DidNotReceive().GetByUserIdAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<int>());
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 50)]
    public async Task GetWorkoutsAsync_AcceptsTheBoundaryValues(int page, int pageSize)
    {
        _workouts.GetByUserIdAsync(Arg.Any<Guid>(), page, pageSize)
            .Returns(((IReadOnlyList<WorkoutSummary>)new List<WorkoutSummary>(), 0));

        var result = await _sut.GetWorkoutsAsync(Guid.NewGuid(), page, pageSize);

        Assert.Empty(result.Workouts);
        Assert.Equal(0, result.TotalPages);
    }

    [Fact]
    public async Task SyncWorkoutAsync_ReturnsTheExistingWorkout_WhenTheClientIdWasAlreadySynced()
    {
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var request = CreateRequest(exerciseId);
        var existing = CreateSavedWorkout(userId, exerciseId);
        _workouts.GetByClientIdWithDetailsAsync(userId, request.ClientId).Returns(existing);

        var result = await _sut.SyncWorkoutAsync(userId, request);

        Assert.Equal(existing.Id, result.Id);
        await _workouts.DidNotReceive().AddAsync(Arg.Any<Workout>());
        await _workouts.DidNotReceive().SaveChangesAsync();
        await _exercises.DidNotReceive().GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>());
    }

    [Fact]
    public async Task SyncWorkoutAsync_StoresTheClientId()
    {
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var request = CreateRequest(exerciseId);
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid> { exerciseId });
        _workouts.GetByIdWithDetailsAsync(Arg.Any<Guid>()).Returns(CreateSavedWorkout(userId, exerciseId));

        await _sut.SyncWorkoutAsync(userId, request);

        await _workouts.Received(1).AddAsync(Arg.Is<Workout>(w => w.ClientId == request.ClientId));
    }

    [Fact]
    public async Task SyncWorkoutAsync_ReturnsTheWinner_WhenAnIdenticalRequestIsSavedAtTheSameTime()
    {
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var request = CreateRequest(exerciseId);
        var winner = CreateSavedWorkout(userId, exerciseId);
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid> { exerciseId });
        // First check: nothing yet. Second check, after the failed save: the other request's workout.
        _workouts.GetByClientIdWithDetailsAsync(userId, request.ClientId).Returns((Workout?)null, winner);
        _workouts.SaveChangesAsync().ThrowsAsync(new DuplicateEntityException("duplicate"));

        var result = await _sut.SyncWorkoutAsync(userId, request);

        Assert.Equal(winner.Id, result.Id);
    }

    [Fact]
    public async Task SyncWorkoutAsync_LooksUpAllExercisesWithOneQuery()
    {
        var userId = Guid.NewGuid();
        var exerciseIds = Enumerable.Range(0, 10).Select(_ => Guid.NewGuid()).ToList();
        var request = CreateRequest(exerciseIds[0]);
        request.Exercises.Clear();
        for (var i = 0; i < exerciseIds.Count; i++)
        {
            var exercise = new SyncExerciseRequest { ExerciseId = exerciseIds[i], Order = i + 1 };
            exercise.Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 10, Weight = 50 });
            request.Exercises.Add(exercise);
        }
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(exerciseIds.ToHashSet());
        _workouts.GetByIdWithDetailsAsync(Arg.Any<Guid>()).Returns(CreateSavedWorkout(userId, exerciseIds[0]));

        await _sut.SyncWorkoutAsync(userId, request);

        await _exercises.Received(1).GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>());
        await _exercises.DidNotReceive().GetByIdAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task SyncWorkoutAsync_NamesEveryMissingExercise_WhenSeveralDoNotExist()
    {
        var missingA = Guid.NewGuid();
        var missingB = Guid.NewGuid();
        var request = CreateRequest(missingA);
        var second = new SyncExerciseRequest { ExerciseId = missingB, Order = 2 };
        second.Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 10, Weight = 50 });
        request.Exercises.Add(second);
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid>());

        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _sut.SyncWorkoutAsync(Guid.NewGuid(), request));

        Assert.Contains(missingA.ToString(), ex.Message);
        Assert.Contains(missingB.ToString(), ex.Message);
        await _workouts.DidNotReceive().AddAsync(Arg.Any<Workout>());
    }

    private static UpdateWorkoutRequest CreateUpdateRequest(params Guid[] exerciseIds)
    {
        var request = new UpdateWorkoutRequest
        {
            Date = new DateTime(2026, 11, 21),
            StartTime = new DateTime(2026, 11, 21, 9, 0, 0),
            EndTime = new DateTime(2026, 11, 21, 10, 30, 0),
            Notes = "Changed notes"
        };

        for (var i = 0; i < exerciseIds.Length; i++)
        {
            var exercise = new SyncExerciseRequest { ExerciseId = exerciseIds[i], Order = i + 1 };
            exercise.Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 5, Weight = 100 });
            request.Exercises.Add(exercise);
        }

        return request;
    }

    [Fact]
    public async Task UpdateWorkoutAsync_ReplacesTheDataOfTheOwnersWorkout()
    {
        var userId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var workout = CreateSavedWorkout(userId, exerciseId);      // 2 exercises, 3 sets
        var reloaded = CreateSavedWorkout(userId, exerciseId);     // what the repository returns after the save
        reloaded.Id = workout.Id;
        _workouts.GetByIdWithDetailsAsync(workout.Id).Returns(workout, reloaded);
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid> { exerciseId });
        var oldExercises = workout.WorkoutExercises.ToList();

        var result = await _sut.UpdateWorkoutAsync(userId, workout.Id, CreateUpdateRequest(exerciseId));

        Assert.Equal(workout.Id, result.Id);
        Assert.Equal("Changed notes", workout.Notes);
        Assert.Equal(DateTimeKind.Utc, workout.Date.Kind);
        Assert.Equal(DateTimeKind.Utc, workout.StartTime.Kind);
        Assert.Equal(90.0, Convert.ToDouble(workout.DurationMinutes));
        Assert.NotNull(workout.UpdatedAt);

        var newExercise = Assert.Single(workout.WorkoutExercises);
        Assert.Equal(exerciseId, newExercise.ExerciseId);
        Assert.DoesNotContain(newExercise, oldExercises);

        _workouts.Received(1).RemoveWorkoutExercises(
            Arg.Is<IEnumerable<WorkoutExercise>>(items => items.Count() == 2));
        await _workouts.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task UpdateWorkoutAsync_ThrowsNotFound_AndChangesNothing_WhenTheWorkoutBelongsToAnotherUser()
    {
        var workout = CreateSavedWorkout(Guid.NewGuid(), Guid.NewGuid());
        workout.Notes = "Original";
        _workouts.GetByIdWithDetailsAsync(workout.Id).Returns(workout);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.UpdateWorkoutAsync(Guid.NewGuid(), workout.Id, CreateUpdateRequest(Guid.NewGuid())));

        Assert.Equal("Original", workout.Notes);
        Assert.Equal(2, workout.WorkoutExercises.Count);
        _workouts.DidNotReceive().RemoveWorkoutExercises(Arg.Any<IEnumerable<WorkoutExercise>>());
        await _workouts.DidNotReceive().SaveChangesAsync();
        await _exercises.DidNotReceive().GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>());
    }

    [Fact]
    public async Task UpdateWorkoutAsync_ThrowsNotFound_WhenTheWorkoutDoesNotExist()
    {
        var workoutId = Guid.NewGuid();
        _workouts.GetByIdWithDetailsAsync(workoutId).Returns((Workout?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.UpdateWorkoutAsync(Guid.NewGuid(), workoutId, CreateUpdateRequest(Guid.NewGuid())));

        await _workouts.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task UpdateWorkoutAsync_ThrowsNotFound_AndChangesNothing_WhenAnExerciseDoesNotExist()
    {
        var userId = Guid.NewGuid();
        var workout = CreateSavedWorkout(userId, Guid.NewGuid());
        workout.Notes = "Original";
        var unknownExercise = Guid.NewGuid();
        _workouts.GetByIdWithDetailsAsync(workout.Id).Returns(workout);
        _exercises.GetExistingIdsAsync(Arg.Any<IEnumerable<Guid>>()).Returns(new HashSet<Guid>());

        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.UpdateWorkoutAsync(userId, workout.Id, CreateUpdateRequest(unknownExercise)));

        Assert.Contains(unknownExercise.ToString(), ex.Message);
        Assert.Equal("Original", workout.Notes);
        Assert.Equal(2, workout.WorkoutExercises.Count);
        _workouts.DidNotReceive().RemoveWorkoutExercises(Arg.Any<IEnumerable<WorkoutExercise>>());
        await _workouts.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task DeleteWorkoutAsync_Succeeds_WhenTheRepositoryDeletedTheWorkout()
    {
        var userId = Guid.NewGuid();
        var workoutId = Guid.NewGuid();
        _workouts.DeleteAsync(userId, workoutId).Returns(true);

        var exception = await Record.ExceptionAsync(() => _sut.DeleteWorkoutAsync(userId, workoutId));

        Assert.Null(exception);
        await _workouts.Received(1).DeleteAsync(userId, workoutId);
    }

    [Fact]
    public async Task DeleteWorkoutAsync_ThrowsNotFound_WhenNothingWasDeleted()
    {
        var userId = Guid.NewGuid();
        var workoutId = Guid.NewGuid();
        _workouts.DeleteAsync(userId, workoutId).Returns(false);

        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeleteWorkoutAsync(userId, workoutId));

        Assert.Equal("Workout not found.", ex.Message);
    }

    [Fact]
    public async Task DeleteWorkoutAsync_AsksTheRepositoryToDeleteOnlyForTheCurrentUser()
    {
        var userId = Guid.NewGuid();
        var workoutId = Guid.NewGuid();
        _workouts.DeleteAsync(Arg.Any<Guid>(), Arg.Any<Guid>()).Returns(false);
        _workouts.DeleteAsync(userId, workoutId).Returns(true);

        await _sut.DeleteWorkoutAsync(userId, workoutId);

        // The user id is part of the query, so a stranger can never delete this workout.
        await _workouts.DidNotReceive().DeleteAsync(Arg.Is<Guid>(id => id != userId), Arg.Any<Guid>());
    }
}