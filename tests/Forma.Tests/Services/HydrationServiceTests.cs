using Forma.Application.DTOs.Hydration;
using Forma.Application.Exceptions;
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
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IWorkoutRepository _workouts = Substitute.For<IWorkoutRepository>();
    private readonly HydrationService _sut;

    public HydrationServiceTests() => _sut = new HydrationService(_waterIntakes, _users, _workouts);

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

    [Fact]
    public async Task GetTodayAsync_ReturnsTargetConsumedAndRemaining_WhenThereIsNoWorkout()
    {
        var user = CreateUser(weightKg: 80);
        _users.GetByIdAsync(user.Id).Returns(user);
        _workouts.GetLatestForDateAsync(user.Id, Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns((Workout?)null);
        _waterIntakes.GetTotalAmountMlAsync(user.Id, Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns(600);

        var result = await _sut.GetTodayAsync(user.Id);

        Assert.Equal(2800, result.TargetMl);
        Assert.Equal(600, result.ConsumedMl);
        Assert.Equal(2200, result.RemainingMl);

        var todayUtc = DateTime.UtcNow.Date;
        await _waterIntakes.Received(1).GetTotalAmountMlAsync(user.Id, todayUtc, todayUtc.AddDays(1));
        await _workouts.Received(1).GetLatestForDateAsync(user.Id, todayUtc, todayUtc.AddDays(1));
    }

    [Fact]
    public async Task GetTodayAsync_AddsTodaysWorkoutBonusToTheTarget()
    {
        var user = CreateUser(weightKg: 80);
        var todayUtc = DateTime.UtcNow.Date;
        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Date = todayUtc,
            StartTime = todayUtc.AddHours(16),
            EndTime = todayUtc.AddHours(17).AddMinutes(30) // 90 minutes
        };
        _users.GetByIdAsync(user.Id).Returns(user);
        _workouts.GetLatestForDateAsync(user.Id, todayUtc, todayUtc.AddDays(1)).Returns(workout);
        _waterIntakes.GetTotalAmountMlAsync(user.Id, todayUtc, todayUtc.AddDays(1)).Returns(250);

        var result = await _sut.GetTodayAsync(user.Id);

        Assert.Equal(3550, result.TargetMl); // 80*35 + 1.5h*500
        Assert.Equal(250, result.ConsumedMl);
        Assert.Equal(3300, result.RemainingMl);
    }

    [Fact]
    public async Task GetTodayAsync_ClampsRemainingToZero_WhenConsumedExceedsTarget()
    {
        var user = CreateUser(weightKg: 60);
        _users.GetByIdAsync(user.Id).Returns(user);
        _workouts.GetLatestForDateAsync(user.Id, Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns((Workout?)null);
        _waterIntakes.GetTotalAmountMlAsync(user.Id, Arg.Any<DateTime>(), Arg.Any<DateTime>()).Returns(3000);

        var result = await _sut.GetTodayAsync(user.Id);

        Assert.Equal(2100, result.TargetMl);
        Assert.Equal(3000, result.ConsumedMl);
        Assert.Equal(0, result.RemainingMl);
    }

    [Fact]
    public async Task GetTodayAsync_ThrowsNotFound_WhenUserDoesNotExist()
    {
        var userId = Guid.NewGuid();
        _users.GetByIdAsync(userId).Returns((User?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetTodayAsync(userId));

        await _waterIntakes.DidNotReceive().GetTotalAmountMlAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>());
    }
}
