using Forma.Application.DTOs.Hydration;
using Forma.Application.Services;
using Forma.Application.Validators.Hydration;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;
using NSubstitute;

namespace Forma.Tests.Services;

public class HydrationServiceTests
{
    private readonly IWaterIntakeRepository _waterIntakes = Substitute.For<IWaterIntakeRepository>();
    private readonly HydrationService _sut;

    public HydrationServiceTests() => _sut = new HydrationService(_waterIntakes);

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

    private static LogWaterIntakeRequest CreateRequest(double amountMl = 250) => new()
    {
        AmountMl = amountMl,
        LoggedAt = DateTime.UtcNow.AddMinutes(-5)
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

    [Fact]
    public async Task LogWaterIntakeAsync_SavesTheIntakeForTheGivenUser()
    {
        var userId = Guid.NewGuid();
        var request = CreateRequest(amountMl: 350);

        var result = await _sut.LogWaterIntakeAsync(userId, request);

        await _waterIntakes.Received(1).AddAsync(Arg.Is<WaterIntake>(w =>
            w.UserId == userId &&
            w.AmountMl == 350 &&
            w.LoggedAt == request.LoggedAt));
        await _waterIntakes.Received(1).SaveChangesAsync();
        Assert.Equal(userId, result.UserId);
        Assert.Equal(350, result.AmountMl);
        Assert.Equal(request.LoggedAt, result.LoggedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-250)]
    [InlineData(2001)]
    [InlineData(100000)]
    public async Task LogWaterIntakeAsync_ThrowsArgumentException_WhenAmountIsInvalid(double amountMl)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.LogWaterIntakeAsync(Guid.NewGuid(), CreateRequest(amountMl)));

        await _waterIntakes.DidNotReceive().AddAsync(Arg.Any<WaterIntake>());
        await _waterIntakes.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task LogWaterIntakeAsync_AcceptsTheUpperLimit()
    {
        var request = CreateRequest(LogWaterIntakeRequestValidator.MaxAmountMl);

        var result = await _sut.LogWaterIntakeAsync(Guid.NewGuid(), request);

        Assert.Equal(LogWaterIntakeRequestValidator.MaxAmountMl, result.AmountMl);
        await _waterIntakes.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task LogWaterIntakeAsync_ThrowsArgumentException_WhenLoggedAtIsInTheFuture()
    {
        var request = CreateRequest();
        request.LoggedAt = DateTime.UtcNow.AddHours(1);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.LogWaterIntakeAsync(Guid.NewGuid(), request));

        await _waterIntakes.DidNotReceive().AddAsync(Arg.Any<WaterIntake>());
        await _waterIntakes.DidNotReceive().SaveChangesAsync();
    }
}
