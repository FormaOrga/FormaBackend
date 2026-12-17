using Forma.Application.Services;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;
using NSubstitute;

namespace Forma.Tests.Services;

public class ExerciseServiceTests
{
    private readonly IExerciseRepository _exercises = Substitute.For<IExerciseRepository>();
    private readonly ExerciseService _sut;

    public ExerciseServiceTests() => _sut = new ExerciseService(_exercises);

    private static Exercise BenchPress() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Barbell Bench Press",
        Equipment = "Barbell",
        Difficulty = "Intermediate",
        MuscleInvolvements = new List<ExerciseMuscleInvolvement>
        {
            new() { Muscle = Muscle.AnteriorDelts, PercentageContribution = 15 },
            new() { Muscle = Muscle.SternocostalHead, PercentageContribution = 60 },
            new() { Muscle = Muscle.ClavicularHead, PercentageContribution = 25 }
        }
    };

    [Fact]
    public async Task GetExercisesAsync_MapsExercisesWithMusclesSortedByContribution()
    {
        var exercise = BenchPress();
        _exercises.GetAllAsync(Arg.Any<Muscle?>())
            .Returns((IEnumerable<Exercise>)new List<Exercise> { exercise });

        var result = await _sut.GetExercisesAsync(null);

        var item = Assert.Single(result);
        Assert.Equal(exercise.Id, item.Id);
        Assert.Equal("Barbell Bench Press", item.Name);
        Assert.Equal("Barbell", item.Equipment);
        Assert.Equal(new[] { 60.0, 25.0, 15.0 }, item.Muscles.Select(m => m.PercentageContribution));
        Assert.Equal("SternocostalHead", item.Muscles[0].MuscleName);
        Assert.Equal(Muscle.SternocostalHead, item.Muscles[0].Muscle);
    }

    [Fact]
    public async Task GetExercisesAsync_PassesTheMuscleFilterToTheRepository()
    {
        _exercises.GetAllAsync(Arg.Any<Muscle?>()).Returns((IEnumerable<Exercise>)new List<Exercise>());

        await _sut.GetExercisesAsync(Muscle.ClavicularHead);

        await _exercises.Received(1).GetAllAsync(Muscle.ClavicularHead);
    }

    [Fact]
    public async Task GetExercisesAsync_ReturnsAnEmptyList_WhenNothingMatches()
    {
        _exercises.GetAllAsync(Arg.Any<Muscle?>()).Returns((IEnumerable<Exercise>)new List<Exercise>());

        var result = await _sut.GetExercisesAsync(Muscle.ClavicularHead);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetExercisesAsync_ThrowsArgumentException_WhenMuscleIsNotDefined()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.GetExercisesAsync((Muscle)999));

        await _exercises.DidNotReceive().GetAllAsync(Arg.Any<Muscle?>());
    }
}