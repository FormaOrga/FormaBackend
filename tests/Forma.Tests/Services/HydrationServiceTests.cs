using Forma.Application.Services;
using Forma.Domain.Entities;
using Forma.Domain.Enums;

namespace Forma.Tests.Services;

public class HydrationServiceTests
{
    private readonly HydrationService _sut = new();

    private static User CreateUser(double weightKg) => new()
    {
        Id = Guid.NewGuid(),
        FullName = "Test User",
        Email = "test@example.com",
        PasswordHash = "hash",
        DateOfBirth = new DateTime(1995, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        Height = 180,
        Weight = weightKg,
        Goal = Goal.MaintainWeight,
        TrainingSince = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public void CalculateDailyTargetMl_UsesWeightOnly_WhenThereIsNoWorkout()
    {
        var user = CreateUser(weightKg: 80);

        var result = _sut.CalculateDailyTargetMl(user, todaysWorkout: null);

        Assert.Equal(2800, result);
    }

    [Fact]
    public void CalculateDailyTargetMl_AddsWorkoutExtra_WhenThereIsAWorkoutThatDay()
    {
        var user = CreateUser(weightKg: 80);
        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Date = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc),
            StartTime = new DateTime(2026, 11, 20, 16, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 11, 20, 17, 30, 0, DateTimeKind.Utc) // 90 minutes
        };

        var result = _sut.CalculateDailyTargetMl(user, workout);

        Assert.Equal(3550, result); // 80*35 + 1.5h*500
    }
}
