using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Forma.Application.DTOs.Food;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Forma.IntegrationTests;

[Collection(ApiCollection.Name)]
public class FoodApiTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public FoodApiTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    private async Task SignInAsync()
    {
        var auth = await AuthApi.RegisterAsync(_factory, _client, AuthApi.NewEmail());
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
    }

    private async Task<FoodListResponse> GetFoodsAsync(string query)
    {
        var response = await _client.GetAsync("/api/foods" + query);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<FoodListResponse>())!;
    }

    [Fact]
    public async Task GetFoods_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/foods?query=chick");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("chick")]
    [InlineData("CHICK")]
    [InlineData("ChIcK")]
    public async Task GetFoods_FindsPartialNamesIgnoringLetterCase(string query)
    {
        await SignInAsync();

        var result = await GetFoodsAsync($"?query={query}");

        Assert.Equal(4, result.TotalCount);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(
            new[] { "Chicken breast, raw", "Chicken liver", "Chicken thigh, raw", "Chickpeas, cooked" },
            result.Foods.Select(f => f.Name));
        Assert.All(result.Foods, f => Assert.Contains("chick", f.Name, StringComparison.OrdinalIgnoreCase));
        var chickenBreast = Assert.Single(result.Foods, f => f.Name == "Chicken breast, raw");
        Assert.Equal(22.5, chickenBreast.Protein);
        Assert.Equal(120, chickenBreast.Calories);
    }

    [Fact]
    public async Task GetFoods_WithoutQuery_ReturnsAllFoodsWithDefaultsAndPer100gValues()
    {
        await SignInAsync();

        var result = await GetFoodsAsync("");

        Assert.Equal(135, result.TotalCount);
        Assert.Equal(20, result.PageSize);
        Assert.Equal(1, result.Page);
        Assert.Equal(7, result.TotalPages);
        Assert.Equal(20, result.Foods.Count);
        Assert.Equal(20, result.Foods.Select(f => f.Id).Distinct().Count());
        Assert.All(result.Foods, f => Assert.True(f.Calories >= 0 && f.Protein >= 0));
    }

    [Fact]
    public async Task GetFoods_PagesThroughResultsWithoutRepeatsOrGaps()
    {
        await SignInAsync();

        var page1 = await GetFoodsAsync("?query=chick&page=1&pageSize=2");
        var page2 = await GetFoodsAsync("?query=chick&page=2&pageSize=2");
        var page3 = await GetFoodsAsync("?query=chick&page=3&pageSize=2");

        Assert.Equal(4, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(2, page1.Foods.Count);
        Assert.Equal(2, page2.Foods.Count);
        Assert.Empty(page3.Foods);
        Assert.Equal(
            new[] { "Chicken breast, raw", "Chicken liver", "Chicken thigh, raw", "Chickpeas, cooked" },
            page1.Foods.Concat(page2.Foods).Select(f => f.Name));
    }

    [Fact]
    public async Task GetFoods_CapsThePageSizeAt50()
    {
        await SignInAsync();

        var atCap = await GetFoodsAsync("?pageSize=50");
        Assert.Equal(50, atCap.PageSize);
        Assert.Equal(50, atCap.Foods.Count);
        Assert.Equal(135, atCap.TotalCount);

        var tooLarge = await _client.GetAsync("/api/foods?pageSize=51");
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);
        Assert.StartsWith("application/problem+json", tooLarge.Content.Headers.ContentType?.ToString());
        using var doc = JsonDocument.Parse(await tooLarge.Content.ReadAsStringAsync());
        Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("pageSize=0")]
    [InlineData("page=abc")]
    [InlineData("pageSize=abc")]
    public async Task GetFoods_WithInvalidPaging_Returns400AsProblemDetails(string query)
    {
        await SignInAsync();

        var response = await _client.GetAsync("/api/foods?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString());
    }

    [Theory]
    [InlineData("zzzz-no-such-food")]
    [InlineData("_")]
    public async Task GetFoods_WithNoMatches_ReturnsAnEmptyPage(string query)
    {
        await SignInAsync();

        var result = await GetFoodsAsync("?query=" + Uri.EscapeDataString(query));

        Assert.Empty(result.Foods);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(0, result.TotalPages);
    }

    [Fact]
    public async Task GetFoods_TreatsLikeWildcardsAsLiteralCharacters()
    {
        await SignInAsync();

        // Only two seeded foods contain a literal '%'; a wildcard search would return all 135.
        var percent = await GetFoodsAsync("?query=%25");
        Assert.Equal(2, percent.TotalCount);
        Assert.Contains(percent.Foods, f => f.Name == "Dark chocolate, 70%");
        Assert.Contains(percent.Foods, f => f.Name == "Ground beef, 90% lean raw");
    }

    [Fact]
    public async Task GetFoods_TrimsSearchTerm()
    {
        await SignInAsync();

        var result = await GetFoodsAsync("?query=%20%20chick%20%20");

        Assert.Equal(4, result.TotalCount);
    }
}
