using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using LandscapeTextEnhancer.Core.Schemas;
using LandscapeTextEnhancer.Tests.TestDoubles;

namespace LandscapeTextEnhancer.Tests.IntegrationTests;

public class EnhanceEndpointTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public EnhanceEndpointTests(TestApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Enhance_ValidInput_Returns200WithExpectedShape()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/enhancements",
            new { text = "got to site had to mow evrything weeds bad did edgin n cleanup" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("enhancedText").GetString().Should().NotBeNullOrEmpty();
        json.GetProperty("model").GetString().Should().Be("fake-model");
        json.GetProperty("inputTokens").GetInt32().Should().BeGreaterThan(0);
        json.GetProperty("outputTokens").GetInt32().Should().BeGreaterThan(0);
        json.GetProperty("latencyMs").GetInt32().Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task Enhance_EmptyText_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/enhancements", new { text = "" });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("error").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Enhance_PiiInput_Returns422WithTypes()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/enhancements",
            new { text = "call john at john@email.com or 555-123-4567" });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("error").GetString().Should().Contain("PII");
        json.GetProperty("piiTypesDetected").GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Enhance_LlmFailure_Returns502_NoStackTrace()
    {
        // Use a separate factory with error-throwing LLM
        await using var errorFactory = new TestApiFactory();
        errorFactory.SetFakeLlm(FakeLlmClient.WithError(new HttpRequestException("OpenAI API returned 529 Overloaded")));
        await errorFactory.InitializeAsync();
        var client = errorFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/enhancements",
            new { text = "did leaf cleanup and gutter clearing" });

        response.StatusCode.Should().Be((HttpStatusCode)502);

        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("Exception");
        body.Should().NotContain("at ");
        body.Should().NotContain("StackTrace");

        var json = JsonSerializer.Deserialize<JsonElement>(body);
        json.GetProperty("error").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Enhance_MalformedJson_Returns400()
    {
        var content = new StringContent("not valid json", Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/v1/enhancements", content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Enhance_MalformedJson_LogsInteraction()
    {
        var content = new StringContent("not valid json", Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/v1/enhancements", content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Verify the malformed request was routed through the pipeline and logged.
        // The middleware sends empty text to the pipeline, which logs it as ValidationError.
        var history = await _client.GetAsync("/api/v1/enhancements?page=1&pageSize=50");
        var json = await history.Content.ReadFromJsonAsync<JsonElement>();

        var logged = false;
        foreach (var item in json.GetProperty("items").EnumerateArray())
        {
            if (item.GetProperty("outcome").GetString() == "ValidationError"
                && item.GetProperty("rawText").GetString() == "")
            {
                logged = true;
                break;
            }
        }
        logged.Should().BeTrue("malformed JSON should be logged as ValidationError via pipeline");
    }

    // --- SSE streaming tests ---

    [Fact]
    public async Task EnhanceStream_ValidInput_ReturnsSSEEvents()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/enhancements/stream",
            new { text = "mowed the lawn and cleaned up debris" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("text/event-stream");

        var body = await response.Content.ReadAsStringAsync();

        // Progressive status messages
        body.Should().Contain("Validating your input");
        body.Should().Contain("Checking for sensitive information");
        body.Should().Contain("Enhancing your text with AI");
        body.Should().Contain("Reviewing enhancement quality");
        body.Should().Contain("event: chunk");
        body.Should().Contain("event: complete");
        body.Should().Contain("enhancedText");
    }

    [Fact]
    public async Task EnhanceStream_EmptyInput_ReturnsErrorAfterValidating()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/enhancements/stream",
            new { text = "" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();

        body.Should().Contain("Validating your input");
        body.Should().Contain("event: error");
        body.Should().NotContain("Enhancing your text");
        body.Should().NotContain("event: chunk");
    }

    [Fact]
    public async Task EnhanceStream_PiiInput_ReturnsErrorAfterScanning()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/enhancements/stream",
            new { text = "call john@email.com about the job" });

        var body = await response.Content.ReadAsStringAsync();

        body.Should().Contain("Validating your input");
        body.Should().Contain("Checking for sensitive information");
        body.Should().Contain("event: error");
        body.Should().Contain("PII");
        body.Should().NotContain("Enhancing your text");
        body.Should().NotContain("event: chunk");
    }
}
