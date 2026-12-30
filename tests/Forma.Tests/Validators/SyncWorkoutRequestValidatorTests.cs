using Forma.Application.DTOs.Workout;
using Forma.Application.Validators.Workout;

namespace Forma.Tests.Validators;

public class SyncWorkoutRequestValidatorTests
{
    private readonly SyncWorkoutRequestValidator _sut = new();

    private static SyncWorkoutRequest ValidRequest(int exercises = 1, int sets = 1)
    {
        var day = DateTime.UtcNow.Date.AddDays(-1);
        var start = day.AddHours(16);
        var request = new SyncWorkoutRequest
        {
            ClientId = Guid.NewGuid(),
            Date = day,
            StartTime = start,
            EndTime = start.AddMinutes(60)
        };

        for (var i = 1; i <= exercises; i++)
        {
            var exercise = new SyncExerciseRequest { ExerciseId = Guid.NewGuid(), Order = i };
            for (var n = 1; n <= sets; n++)
                exercise.Sets.Add(new SyncSetRequest { SetNumber = n, Reps = 10, Weight = 50 });
            request.Exercises.Add(exercise);
        }

        return request;
    }

    [Fact]
    public void AValidRequest_Passes()
    {
        Assert.True(_sut.Validate(ValidRequest(exercises: 3, sets: 3)).IsValid);
    }

    [Fact]
    public void TheMaximumSizes_Pass()
    {
        Assert.True(_sut.Validate(ValidRequest(exercises: 30, sets: 30)).IsValid);
    }

    public static TheoryData<string, Func<SyncWorkoutRequest>, string> InvalidRequests => new()
    {
        { "empty client id", () => { var r = ValidRequest(); r.ClientId = Guid.Empty; return r; }, "Client id is required" },
        { "31 exercises", () => ValidRequest(exercises: 31), "at most 30 exercises" },
        { "31 sets", () => ValidRequest(sets: 31), "at most 30 sets" },
        { "duplicate exercise id", () => { var r = ValidRequest(2); r.Exercises[1].ExerciseId = r.Exercises[0].ExerciseId; return r; }, "only once" },
        { "duplicate exercise order", () => { var r = ValidRequest(2); r.Exercises[1].Order = 1; return r; }, "order values must be unique" },
        { "duplicate set number", () => { var r = ValidRequest(sets: 2); r.Exercises[0].Sets[1].SetNumber = 1; return r; }, "Set numbers must be unique" },
        { "reps above the limit", () => { var r = ValidRequest(); r.Exercises[0].Sets[0].Reps = 1001; return r; }, "Reps must be between" },
        { "weight above the limit", () => { var r = ValidRequest(); r.Exercises[0].Sets[0].Weight = 1001; return r; }, "Weight must be between" },
        { "rest above the limit", () => { var r = ValidRequest(); r.Exercises[0].Sets[0].RestSeconds = 3601; return r; }, "Rest time must be between" },
        { "RPE above 10", () => { var r = ValidRequest(); r.Exercises[0].Sets[0].RPE = 11; return r; }, "RPE must be between" },
        { "notes too long", () => { var r = ValidRequest(); r.Notes = new string('x', 2001); return r; }, "Notes cannot be longer" },
        { "workout longer than 24 hours", () => { var r = ValidRequest(); r.EndTime = r.StartTime.AddHours(25); return r; }, "longer than 24 hours" },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public void AnInvalidRequest_IsRejected_WithAClearMessage(string name, Func<SyncWorkoutRequest> build, string expectedMessage)
    {
        var result = _sut.Validate(build());

        Assert.False(result.IsValid, name);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains(expectedMessage));
    }

    [Fact]
    public void TheDuplicateMessage_NamesTheRepeatedExerciseId()
    {
        var request = ValidRequest(2);
        request.Exercises[1].ExerciseId = request.Exercises[0].ExerciseId;

        var result = _sut.Validate(request);

        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains(request.Exercises[0].ExerciseId.ToString()));
    }
}