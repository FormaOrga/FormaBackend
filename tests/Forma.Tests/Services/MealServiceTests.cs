using Forma.Application.DTOs.Meal;
using Forma.Application.Exceptions;
using Forma.Application.Services;
using Forma.Domain.Entities;
using Forma.Domain.Enums;
using Forma.Domain.Interfaces;
using NSubstitute;

namespace Forma.Tests.Services;

public class MealServiceTests
{
    private static readonly Guid AppleId = Guid.Parse("8d978327-7ec8-5285-ac0e-293aacb6b55f");
    private static readonly Guid ChickenId = Guid.Parse("5b766ef3-97c6-54ab-9585-8ab8cc5655c5");

    private readonly IMealRepository _meals = Substitute.For<IMealRepository>();
    private readonly IFoodItemRepository _foodItems = Substitute.For<IFoodItemRepository>();
    private readonly MealService _sut;

    public MealServiceTests() => _sut = new MealService(_meals, _foodItems);

    private static CreateMealRequest CreateRequest() => new()
    {
        Type = MealType.Lunch,
        LoggedAt = new DateTime(2026, 11, 20, 12, 30, 0, DateTimeKind.Utc),
        Notes = "Post-workout lunch",
        Foods =
        {
            new CreateMealFoodRequest { FoodItemId = ChickenId, QuantityGrams = 200 },
            new CreateMealFoodRequest { FoodItemId = AppleId, QuantityGrams = 150 }
        }
    };

    [Fact]
    public async Task CreateMealAsync_SavesMealAndItemsTogetherInOneSave_ForTheGivenUser()
    {
        var userId = Guid.NewGuid();
        var request = CreateRequest();
        Meal? added = null;

        _foodItems.GetExistingIdsAsync(Arg.Any<List<Guid>>())
            .Returns(new HashSet<Guid> { AppleId, ChickenId });
        _meals.AddAsync(Arg.Do<Meal>(m => added = m)).Returns(Task.CompletedTask);
        _meals.GetByIdWithItemsAsync(Arg.Any<Guid>()).Returns(_ => added);

        var result = await _sut.CreateMealAsync(userId, request);

        Assert.NotNull(added);
        Assert.Equal(userId, added!.UserId);
        Assert.Equal(MealType.Lunch, added.Type);
        Assert.Equal(request.LoggedAt, added.LoggedAt);
        Assert.Equal("Post-workout lunch", added.Notes);
        Assert.Equal(2, added.MealFoodItems.Count);
        Assert.Equal(200, added.MealFoodItems.Single(i => i.FoodItemId == ChickenId).QuantityGrams);
        Assert.Equal(150, added.MealFoodItems.Single(i => i.FoodItemId == AppleId).QuantityGrams);

        // The aggregate is added once and saved once: meal and items commit together.
        await _meals.Received(1).AddAsync(Arg.Any<Meal>());
        await _meals.Received(1).SaveChangesAsync();

        Assert.Equal(added.Id, result.Id);
        Assert.Equal(userId, result.UserId);
        Assert.Equal(MealType.Lunch, result.Type);
        Assert.Equal(2, result.Foods.Count);
    }

    [Fact]
    public async Task CreateMealAsync_ThrowsNotFound_WhenAFoodIdIsUnknown_AndSavesNothing()
    {
        var request = CreateRequest();
        _foodItems.GetExistingIdsAsync(Arg.Any<List<Guid>>())
            .Returns(new HashSet<Guid> { AppleId }); // chicken id is missing

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateMealAsync(Guid.NewGuid(), request));

        await _meals.DidNotReceive().AddAsync(Arg.Any<Meal>());
        await _meals.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task CreateMealAsync_ThrowsNotFound_WhenMultipleFoodIdsAreUnknown()
    {
        var request = CreateRequest();
        _foodItems.GetExistingIdsAsync(Arg.Any<List<Guid>>())
            .Returns(new HashSet<Guid>());

        var exception = await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.CreateMealAsync(Guid.NewGuid(), request));

        Assert.Contains(AppleId.ToString(), exception.Message);
        Assert.Contains(ChickenId.ToString(), exception.Message);
        await _meals.DidNotReceive().SaveChangesAsync();
    }
}
