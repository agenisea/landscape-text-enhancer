using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using LandscapeTextEnhancer.Tests.IntegrationTests;

namespace LandscapeTextEnhancer.Evals;

/// <summary>
/// Deterministic full-pipeline verification — no LLM calls.
/// Uses FakeLlmClient via TestApiFactory.
/// </summary>
public class PipelineEvals : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public PipelineEvals(TestApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AllOutcomeTypes_LogCorrectly()
    {
        // Success
        var success = await _client.PostAsJsonAsync("/api/v1/enhancements",
            new { text = "mowed the lawn and did edging" });
        success.StatusCode.Should().Be(HttpStatusCode.OK);

        // ValidationError
        var validation = await _client.PostAsJsonAsync("/api/v1/enhancements", new { text = "" });
        validation.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // PiiRejected
        var pii = await _client.PostAsJsonAsync("/api/v1/enhancements",
            new { text = "email john@test.com about the job" });
        pii.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Verify history contains all outcomes
        var history = await _client.GetAsync("/api/v1/enhancements?page=1&pageSize=50");
        var json = await history.Content.ReadFromJsonAsync<JsonElement>();
        var items = json.GetProperty("items");

        var outcomes = new List<string>();
        foreach (var item in items.EnumerateArray())
            outcomes.Add(item.GetProperty("outcome").GetString()!);

        outcomes.Should().Contain("Success");
        outcomes.Should().Contain("ValidationError");
        outcomes.Should().Contain("PiiRejected");
    }

    [Fact]
    public async Task EnhanceThenHistory_RoundTrip()
    {
        // Enhance a note
        var enhanceResponse = await _client.PostAsJsonAsync("/api/v1/enhancements",
            new { text = "trimmed hedges and blew off walkway" });
        enhanceResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify it appears as the most recent item in history.
        // The enhance response doesn't include an interactionId (the spec
        // only requires model, tokens, and latency in the response). Instead of
        // correlating by ID, we rely on history being ordered by created_at DESC —
        // the first item on page 1 is always the interaction we just created.
        var historyResponse = await _client.GetAsync("/api/v1/enhancements?page=1&pageSize=1");
        var historyJson = await historyResponse.Content.ReadFromJsonAsync<JsonElement>();
        var firstItem = historyJson.GetProperty("items")[0];

        firstItem.GetProperty("outcome").GetString().Should().Be("Success");
        firstItem.GetProperty("rawText").GetString().Should().Be("trimmed hedges and blew off walkway");
        firstItem.GetProperty("enhancedText").GetString().Should().NotBeNullOrEmpty();
    }
}
