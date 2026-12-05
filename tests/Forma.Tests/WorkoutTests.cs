using Forma.Domain.Entities;

namespace Forma.Tests;

public class WorkoutTests
{
    [Fact]
    public void DurationMinutes_ReturnsDifference_WhenEndTimeIsSet()
    {
        var workout = new Workout
        {
            StartTime = new DateTime(2026, 11, 20, 16, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 11, 20, 17, 10, 0, DateTimeKind.Utc)
        };

        Assert.Equal(70.0, Convert.ToDouble(workout.DurationMinutes));
    }

    [Fact]
    public void DurationMinutes_IsNull_WhenEndTimeIsMissing()
    {
        var workout = new Workout
        {
            StartTime = new DateTime(2026, 11, 20, 16, 0, 0, DateTimeKind.Utc),
            EndTime = null
        };

        Assert.Null(workout.DurationMinutes);
    }
}
