using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace LandscapeTextEnhancer.Tests.IntegrationTests;

public class HistoryEndpointTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public HistoryEndpointTests(TestApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task History_ReturnsOkWithPaginationShape()
    {
        var response = await _client.GetAsync("/api/v1/enhancements");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("items").GetArrayLength().Should().BeGreaterThanOrEqualTo(0);
        json.GetProperty("page").GetInt32().Should().BeGreaterThanOrEqualTo(1);
        json.GetProperty("pageSize").GetInt32().Should().BeGreaterThan(0);
        json.TryGetProperty("totalCount", out _).Should().BeTrue();
        json.TryGetProperty("totalPages", out _).Should().BeTrue();
    }

    [Fact]
    public async Task History_AfterEnhance_ContainsNewInteraction()
    {
        // Create an interaction first
        await _client.PostAsJsonAsync("/api/v1/enhancements", new { text = "did some cleanup work today" });

        var response = await _client.GetAsync("/api/v1/enhancements?page=1&pageSize=5");
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        json.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);
        var items = json.GetProperty("items");
        items.GetArrayLength().Should().BeGreaterThan(0);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(-1, 5)]
    public async Task History_InvalidParams_Returns400(int page, int pageSize)
    {
        var response = await _client.GetAsync($"/api/v1/enhancements?page={page}&pageSize={pageSize}");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task History_Pagination_TotalPagesCalculatedCorrectly()
    {
        // Add a known interaction so we can verify math
        await _client.PostAsJsonAsync("/api/v1/enhancements", new { text = "test pagination input" });

        var response = await _client.GetAsync("/api/v1/enhancements?page=1&pageSize=5");
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        var totalCount = json.GetProperty("totalCount").GetInt32();
        var totalPages = json.GetProperty("totalPages").GetInt32();
        var pageSize = json.GetProperty("pageSize").GetInt32();

        totalCount.Should().BeGreaterThan(0);
        pageSize.Should().Be(5);
        totalPages.Should().Be((int)Math.Ceiling(totalCount / (double)pageSize));
    }
}
