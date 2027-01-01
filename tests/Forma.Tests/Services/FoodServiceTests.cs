using Forma.Application.Services;
using Forma.Domain.Entities;
using Forma.Domain.Interfaces;
using NSubstitute;

namespace Forma.Tests.Services;

public class FoodServiceTests
{
    private readonly IFoodItemRepository _foodItems = Substitute.For<IFoodItemRepository>();
    private readonly FoodService _sut;

    public FoodServiceTests() => _sut = new FoodService(_foodItems);

    private static FoodItem CreateFood(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Calories = 120,
        Protein = 22.5,
        Carbohydrates = 1.2,
        Fats = 2.6,
        VitaminC = 3.5
    };

    [Fact]
    public async Task SearchFoodsAsync_PassesTheTrimmedQueryAndPagingToTheRepository()
    {
        var food = CreateFood("Chicken breast, raw");
        _foodItems.SearchAsync("chick", 2, 10).Returns((new[] { food }, 25));

        var result = await _sut.SearchFoodsAsync("  chick  ", 2, 10);

        await _foodItems.Received(1).SearchAsync("chick", 2, 10);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(3, result.TotalPages);
        var returned = Assert.Single(result.Foods);
        Assert.Equal(food.Id, returned.Id);
        Assert.Equal(food.Name, returned.Name);
        Assert.Equal(22.5, returned.Protein);
        Assert.Equal(3.5, returned.VitaminC);
    }

    [Fact]
    public async Task SearchFoodsAsync_AllowsAnEmptyQuery()
    {
        _foodItems.SearchAsync(null, 1, 20).Returns((Array.Empty<FoodItem>(), 0));

        var result = await _sut.SearchFoodsAsync(null, 1, 20);

        await _foodItems.Received(1).SearchAsync(null, 1, 20);
        Assert.Empty(result.Foods);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1_000_001)]
    public async Task SearchFoodsAsync_RejectsInvalidPage(int page)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.SearchFoodsAsync("chick", page, 20));

        await _foodItems.DidNotReceive().SearchAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(FoodService.MaxPageSize + 1)]
    public async Task SearchFoodsAsync_RejectsPageSizeAboveTheCap(int pageSize)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.SearchFoodsAsync("chick", 1, pageSize));

        await _foodItems.DidNotReceive().SearchAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>());
    }

    [Fact]
    public async Task SearchFoodsAsync_AcceptsTheMaximumPageSize()
    {
        _foodItems.SearchAsync(null, 1, FoodService.MaxPageSize).Returns((Array.Empty<FoodItem>(), 0));

        var result = await _sut.SearchFoodsAsync(null, 1, FoodService.MaxPageSize);

        Assert.Equal(FoodService.MaxPageSize, result.PageSize);
        await _foodItems.Received(1).SearchAsync(null, 1, FoodService.MaxPageSize);
    }
}
