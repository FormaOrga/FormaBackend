using Forma.Application.DTOs.Workout;
using Forma.Application.Validators.Workout;

namespace Forma.Tests.Validators;

public class UpdateWorkoutRequestValidatorTests
{
    private readonly UpdateWorkoutRequestValidator _sut = new();

    private static UpdateWorkoutRequest ValidRequest(int exercises = 1)
    {
        var day = DateTime.UtcNow.Date.AddDays(-1);
        var start = day.AddHours(16);
        var request = new UpdateWorkoutRequest { Date = day, StartTime = start, EndTime = start.AddMinutes(60) };

        for (var i = 1; i <= exercises; i++)
        {
            var exercise = new SyncExerciseRequest { ExerciseId = Guid.NewGuid(), Order = i };
            exercise.Sets.Add(new SyncSetRequest { SetNumber = 1, Reps = 10, Weight = 50 });
            request.Exercises.Add(exercise);
        }

        return request;
    }

    [Fact]
    public void AValidRequest_Passes_WithoutAClientId()
    {
        Assert.True(_sut.Validate(ValidRequest(exercises: 3)).IsValid);
    }

    [Fact]
    public void ADuplicateExercise_IsRejected()
    {
        var request = ValidRequest(2);
        request.Exercises[1].ExerciseId = request.Exercises[0].ExerciseId;

        var result = _sut.Validate(request);

        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("only once"));
    }

    [Fact]
    public void ABadSet_IsRejected()
    {
        var request = ValidRequest();
        request.Exercises[0].Sets[0].Reps = 0;

        Assert.False(_sut.Validate(request).IsValid);
    }

    [Fact]
    public void AnEmptyWorkout_IsRejected()
    {
        var request = ValidRequest();
        request.Exercises.Clear();

        Assert.False(_sut.Validate(request).IsValid);
    }
}