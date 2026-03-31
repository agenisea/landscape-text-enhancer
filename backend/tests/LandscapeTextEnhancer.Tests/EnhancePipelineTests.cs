using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using LandscapeTextEnhancer.Core;
using LandscapeTextEnhancer.Core.Entities;
using LandscapeTextEnhancer.Core.Schemas;
using LandscapeTextEnhancer.Infrastructure.AI;
using LandscapeTextEnhancer.Service;
using LandscapeTextEnhancer.Tests.TestDoubles;

namespace LandscapeTextEnhancer.Tests;

public class EnhancePipelineTests
{
    private readonly FakeLlmClient _fakeLlm = FakeLlmClient.WithResponse("Work completed:\n- Mowed the lawn\n- Edging done");
    private readonly TestInteractionRepository _repo = new();

    private EnhancePipeline CreatePipeline(FakeLlmClient? llm = null) => new(
        llm ?? _fakeLlm,
        _repo,
        NullLogger<EnhancePipeline>.Instance,
        "test-model");

    [Fact]
    public async Task RunAsync_ValidInput_ReturnsSuccess()
    {
        var pipeline = CreatePipeline();
        var result = await pipeline.RunAsync(new EnhanceRequest("mowed the lawn did edging"));

        result.Outcome.Should().Be(InteractionOutcome.Success);
        result.EnhancedText.Should().NotBeNullOrEmpty();
        result.Model.Should().Be("fake-model");
        result.InputTokens.Should().Be(100);
        result.OutputTokens.Should().Be(50);
        result.InteractionId.Should().NotBeNullOrEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task RunAsync_EmptyOrWhitespace_ReturnsValidationFailure(string? input)
    {
        var pipeline = CreatePipeline();
        var result = await pipeline.RunAsync(new EnhanceRequest(input!));

        result.Outcome.Should().Be(InteractionOutcome.ValidationError);
        result.ErrorMessage.Should().Be(UserMessages.TextRequired);
        _fakeLlm.CapturedRequests.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_TooLong_ReturnsValidationFailure()
    {
        var pipeline = CreatePipeline();
        var longText = new string('a', AppConstants.MaxTextLength + 1);
        var result = await pipeline.RunAsync(new EnhanceRequest(longText));

        result.Outcome.Should().Be(InteractionOutcome.ValidationError);
        _fakeLlm.CapturedRequests.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_PiiDetected_ReturnsPiiRejection()
    {
        var pipeline = CreatePipeline();
        var result = await pipeline.RunAsync(new EnhanceRequest("call john@email.com at 555-123-4567"));

        result.Outcome.Should().Be(InteractionOutcome.PiiRejected);
        result.PiiTypes.Should().Contain("email");
        result.PiiTypes.Should().Contain("phone");
        _fakeLlm.CapturedRequests.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_LlmThrows_ReturnsLlmFailure_StillLogs()
    {
        var errorLlm = FakeLlmClient.WithError(new HttpRequestException("API error"));
        var pipeline = CreatePipeline(errorLlm);
        var result = await pipeline.RunAsync(new EnhanceRequest("valid input text"));

        result.Outcome.Should().Be(InteractionOutcome.LlmError);
        result.ErrorMessage.Should().Be(UserMessages.LlmUnavailable);
        result.InteractionId.Should().NotBeNullOrEmpty();
        _repo.Interactions.Should().HaveCount(1);
        _repo.Interactions[0].Outcome.Should().Be(InteractionOutcome.LlmError);
    }

    [Fact]
    public async Task RunAsync_SystemPromptPassedToLlm()
    {
        var pipeline = CreatePipeline();
        await pipeline.RunAsync(new EnhanceRequest("some valid text"));

        _fakeLlm.CapturedRequests.Should().HaveCount(1);
        _fakeLlm.CapturedRequests[0].SystemPrompt.Should().Contain("Lanny");
        _fakeLlm.CapturedRequests[0].UserMessage.Should().Be("some valid text");
    }

    [Fact]
    public async Task RunAsync_ValidationError_LogsInteraction()
    {
        var pipeline = CreatePipeline();
        await pipeline.RunAsync(new EnhanceRequest(""));

        _repo.Interactions.Should().HaveCount(1);
        _repo.Interactions[0].Outcome.Should().Be(InteractionOutcome.ValidationError);
        _repo.Interactions[0].Model.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_PiiRejection_LogsInteraction()
    {
        var pipeline = CreatePipeline();
        await pipeline.RunAsync(new EnhanceRequest("email me at test@test.com"));

        _repo.Interactions.Should().HaveCount(1);
        _repo.Interactions[0].Outcome.Should().Be(InteractionOutcome.PiiRejected);
        _repo.Interactions[0].Model.Should().BeNull();
    }

    [Fact]
    public async Task RunAsync_LlmError_LogsWithAttemptedModel()
    {
        var errorLlm = FakeLlmClient.WithError(new Exception("timeout"));
        var pipeline = CreatePipeline(errorLlm);
        await pipeline.RunAsync(new EnhanceRequest("valid text here"));

        _repo.Interactions.Should().HaveCount(1);
        _repo.Interactions[0].Model.Should().Be("test-model");
    }

    [Fact]
    public async Task RunAsync_UnavailableLlm_ReturnsLlmFailure_AndLogs()
    {
        var unavailableLlm = new UnavailableLlmClient();
        var pipeline = new EnhancePipeline(unavailableLlm, _repo,
            NullLogger<EnhancePipeline>.Instance, "test-model");
        var result = await pipeline.RunAsync(new EnhanceRequest("valid input text"));

        result.Outcome.Should().Be(InteractionOutcome.LlmError);
        result.ErrorMessage.Should().Be(UserMessages.LlmUnavailable);
        _repo.Interactions.Should().HaveCount(1);
        _repo.Interactions[0].Outcome.Should().Be(InteractionOutcome.LlmError);
    }

    [Fact]
    public async Task RunAsync_Success_LogsAllFields()
    {
        var pipeline = CreatePipeline();
        await pipeline.RunAsync(new EnhanceRequest("did some work today"));

        _repo.Interactions.Should().HaveCount(1);
        var interaction = _repo.Interactions[0];
        interaction.RawText.Should().Be("did some work today");
        interaction.EnhancedText.Should().NotBeNullOrEmpty();
        interaction.Outcome.Should().Be(InteractionOutcome.Success);
        interaction.Model.Should().Be("fake-model");
        interaction.InputTokens.Should().Be(100);
        interaction.OutputTokens.Should().Be(50);
        interaction.LatencyMs.Should().BeGreaterThanOrEqualTo(0);
    }

    // --- Output validation ---

    [Fact]
    public async Task RunAsync_LlmOutputLeaksPrompt_ReturnsLlmError()
    {
        var leakyLlm = FakeLlmClient.WithResponse("Job To Be Done\n- This leaks the system prompt");
        var pipeline = CreatePipeline(leakyLlm);
        var result = await pipeline.RunAsync(new EnhanceRequest("valid input text"));

        result.Outcome.Should().Be(InteractionOutcome.LlmError);
        result.ErrorMessage.Should().Be(UserMessages.LlmUnavailable);
        _repo.Interactions.Should().ContainSingle(i => i.Outcome == InteractionOutcome.LlmError);
    }

    [Fact]
    public async Task RunAsync_LlmOutputContainsPii_ReturnsLlmError()
    {
        var piiLlm = FakeLlmClient.WithResponse("- Contact john@example.com for the estimate");
        var pipeline = CreatePipeline(piiLlm);
        var result = await pipeline.RunAsync(new EnhanceRequest("valid input text"));

        result.Outcome.Should().Be(InteractionOutcome.LlmError);
        result.ErrorMessage.Should().Be(UserMessages.LlmUnavailable);
        _repo.Interactions.Should().ContainSingle(i => i.Outcome == InteractionOutcome.LlmError);
    }

    [Fact]
    public async Task RunAsync_LlmOutputMissingBullets_StillServed()
    {
        var noBulletsLlm = FakeLlmClient.WithResponse("The lawn was mowed and edging was completed.");
        var pipeline = CreatePipeline(noBulletsLlm);
        var result = await pipeline.RunAsync(new EnhanceRequest("valid input text"));

        result.Outcome.Should().Be(InteractionOutcome.Success);
        result.EnhancedText.Should().Be("The lawn was mowed and edging was completed.");
    }

    // --- Boundary + trimming ---

    [Fact]
    public async Task RunAsync_ExactlyMaxLength_Succeeds()
    {
        var pipeline = CreatePipeline();
        var exactText = new string('a', AppConstants.MaxTextLength);
        var result = await pipeline.RunAsync(new EnhanceRequest(exactText));

        result.Outcome.Should().Be(InteractionOutcome.Success);
    }

    [Fact]
    public async Task RunAsync_InputIsTrimmed()
    {
        var pipeline = CreatePipeline();
        await pipeline.RunAsync(new EnhanceRequest("  some valid text  "));

        _fakeLlm.CapturedRequests.Should().HaveCount(1);
        _fakeLlm.CapturedRequests[0].UserMessage.Should().Be("some valid text");
    }
}

/// <summary>
/// In-memory repository for unit tests — no SQLite needed.
/// </summary>
internal class TestInteractionRepository : Core.Interfaces.IInteractionRepository
{
    public List<Interaction> Interactions { get; } = [];

    public Task AddAsync(Interaction interaction, CancellationToken ct = default)
    {
        Interactions.Add(interaction);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Interaction>> GetPagedAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var result = Interactions
            .OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();
        return Task.FromResult<IReadOnlyList<Interaction>>(result);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        Task.FromResult(Interactions.Count);
}
