using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using LandscapeTextEnhancer.Core;
using LandscapeTextEnhancer.Core.Entities;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Core.Schemas;

namespace LandscapeTextEnhancer.Service;

public class EnhancePipeline(
    ILlmClient llmClient,
    IInteractionRepository repository,
    ILogger<EnhancePipeline> logger,
    string model)
{
    private readonly string _model = model;

    public async Task<EnhanceResult> RunAsync(EnhanceRequest request, CancellationToken ct = default)
    {
        var startTime = Stopwatch.GetTimestamp();

        // 1. Validate
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > AppConstants.MaxTextLength)
        {
            var elapsed = ElapsedMs(startTime);
            logger.LogWarning("Validation failed: length={Length}", text?.Length ?? 0);
            var validation = await LogInteractionAsync(text ?? "", null, UserMessages.TextRequired,
                InteractionOutcome.ValidationError, null, elapsed, ct);
            return EnhanceResult.ValidationFailure(UserMessages.TextRequired, validation.Id);
        }

        // 2. PII scan
        var pii = PiiDetector.Scan(text);
        if (pii.HasPii)
        {
            var elapsed = ElapsedMs(startTime);
            var msg = string.Format(UserMessages.PiiDetected, string.Join(", ", pii.TypesFound));
            logger.LogWarning("PII detected: types={PiiTypes}", string.Join(", ", pii.TypesFound));
            var piiInteraction = await LogInteractionAsync(text, null, msg,
                InteractionOutcome.PiiRejected, null, elapsed, ct);
            return EnhanceResult.PiiRejection(msg, pii.TypesFound, piiInteraction.Id);
        }

        // 3. LLM call
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(AppConstants.LlmTimeoutSeconds));

            var llmRequest = new LlmRequest(SystemPrompts.TextEnhancement, text, _model);
            var llmResponse = await llmClient.CompleteAsync(llmRequest, cts.Token);

            // 4. Output validation
            var enhancedText = llmResponse.Text;

            var formatCheck = OutputValidator.ValidateFormat(enhancedText, logger);
            if (!formatCheck.IsValid)
                logger.LogWarning("Output format warning: {Warning}", formatCheck.Warning);

            var safetyCheck = OutputValidator.ValidateSafety(enhancedText, logger);
            if (!safetyCheck.IsValid)
            {
                // Safety failure — LLM output contained PII or leaked prompt content.
                // Log as LlmError (the LLM's output was unusable) and return 502.
                var safetyElapsed = ElapsedMs(startTime);
                logger.LogWarning("Output safety failure: {Warning}", safetyCheck.Warning);
                var safetyInteraction = await LogInteractionAsync(text, null, safetyCheck.Warning,
                    InteractionOutcome.LlmError, llmResponse, safetyElapsed, ct);
                return EnhanceResult.LlmFailure(UserMessages.LlmUnavailable, safetyInteraction.Id);
            }

            var elapsed = ElapsedMs(startTime);
            logger.LogInformation(
                "Enhancement complete: model={Model} tokens={Input}/{Output} latency={LatencyMs}ms",
                llmResponse.Model, llmResponse.InputTokens, llmResponse.OutputTokens, elapsed);

            var interaction = await LogInteractionAsync(text, enhancedText, null,
                InteractionOutcome.Success, llmResponse, elapsed, ct);

            return EnhanceResult.Ok(enhancedText, llmResponse.Model,
                llmResponse.InputTokens, llmResponse.OutputTokens,
                elapsed, interaction.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var elapsed = ElapsedMs(startTime);
            logger.LogError(ex, "LLM call failed: error={Error}", ex.Message);

            var interaction = await LogInteractionAsync(text, null, ex.Message,
                InteractionOutcome.LlmError, null, elapsed, ct);

            return EnhanceResult.LlmFailure(UserMessages.LlmUnavailable, interaction.Id);
        }
    }

    /// <summary>
    /// Streaming enhancement — emits domain events via onEvent callback.
    /// Channel and SSE transport live in the endpoint layer (not here).
    /// </summary>
    public async Task StreamAsync(
        string rawText,
        Action<string, object> onEvent,
        CancellationToken ct = default)
    {
        var startTime = Stopwatch.GetTimestamp();

        // 1. Validate
        onEvent("status", new { message = UserMessages.StatusValidating });
        var text = rawText?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > AppConstants.MaxTextLength)
        {
            var elapsed = ElapsedMs(startTime);
            await LogInteractionAsync(text ?? "", null, UserMessages.TextRequired,
                InteractionOutcome.ValidationError, null, elapsed, ct);
            onEvent("error", new { error = UserMessages.TextRequired });
            return;
        }

        // 2. PII scan
        onEvent("status", new { message = UserMessages.StatusScanningPii });
        var pii = PiiDetector.Scan(text);
        if (pii.HasPii)
        {
            var elapsed = ElapsedMs(startTime);
            var msg = string.Format(UserMessages.PiiDetected, string.Join(", ", pii.TypesFound));
            await LogInteractionAsync(text, null, msg,
                InteractionOutcome.PiiRejected, null, elapsed, ct);
            onEvent("error", new { error = msg, piiTypesDetected = pii.TypesFound });
            return;
        }

        // 3. LLM call + stream chunks
        onEvent("status", new { message = UserMessages.StatusEnhancing });
        var fullText = new StringBuilder();
        string? streamModel = null;
        int? inputTokens = null;
        int? outputTokens = null;

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(AppConstants.LlmTimeoutSeconds));

            var llmRequest = new LlmRequest(SystemPrompts.TextEnhancement, text, _model);

            await foreach (var chunk in llmClient.StreamAsync(llmRequest, cts.Token))
            {
                if (chunk.IsComplete)
                {
                    streamModel = chunk.Model;
                    inputTokens = chunk.InputTokens;
                    outputTokens = chunk.OutputTokens;
                }
                else if (!string.IsNullOrEmpty(chunk.Text))
                {
                    fullText.Append(chunk.Text);
                    onEvent("chunk", new { text = chunk.Text });
                }
            }

            // 4. Validate output
            onEvent("status", new { message = UserMessages.StatusValidatingOutput });
            var enhancedText = fullText.ToString();

            var formatCheck = OutputValidator.ValidateFormat(enhancedText, logger);
            if (!formatCheck.IsValid)
                logger.LogWarning("Output format warning: {Warning}", formatCheck.Warning);

            var safetyCheck = OutputValidator.ValidateSafety(enhancedText, logger);
            if (!safetyCheck.IsValid)
            {
                var safetyElapsed = ElapsedMs(startTime);
                logger.LogWarning("Output safety failure: {Warning}", safetyCheck.Warning);
                await LogInteractionAsync(text, null, safetyCheck.Warning,
                    InteractionOutcome.LlmError, null, safetyElapsed, ct);
                onEvent("error", new { error = UserMessages.LlmUnavailable });
                return;
            }

            var elapsed = ElapsedMs(startTime);
            var llmResponse = new LlmResponse(enhancedText, streamModel ?? _model,
                inputTokens ?? 0, outputTokens ?? 0);
            var interaction = await LogInteractionAsync(text, enhancedText, null,
                InteractionOutcome.Success, llmResponse, elapsed, ct);

            logger.LogInformation(
                "Stream complete: model={Model} tokens={Input}/{Output} latency={LatencyMs}ms",
                streamModel, inputTokens, outputTokens, elapsed);

            onEvent("complete", new
            {
                enhancedText,
                model = llmResponse.Model,
                inputTokens = llmResponse.InputTokens,
                outputTokens = llmResponse.OutputTokens,
                latencyMs = elapsed
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var elapsed = ElapsedMs(startTime);
            logger.LogError(ex, "LLM stream failed: error={Error}", ex.Message);

            var interaction = await LogInteractionAsync(text, null, ex.Message,
                InteractionOutcome.LlmError, null, elapsed, ct);

            onEvent("error", new { error = UserMessages.LlmUnavailable });
        }
    }

    private async Task<Interaction> LogInteractionAsync(
        string rawText, string? enhancedText, string? errorMessage,
        InteractionOutcome outcome, LlmResponse? llmResponse,
        int latencyMs, CancellationToken ct)
    {
        var interaction = new Interaction
        {
            RawText = rawText,
            EnhancedText = enhancedText,
            ErrorMessage = errorMessage,
            Outcome = outcome,
            Model = llmResponse?.Model ?? (outcome == InteractionOutcome.LlmError ? _model : null),
            InputTokens = llmResponse?.InputTokens,
            OutputTokens = llmResponse?.OutputTokens,
            LatencyMs = latencyMs
        };

        await repository.AddAsync(interaction, ct);
        return interaction;
    }

    private static int ElapsedMs(long startTime) =>
        (int)((Stopwatch.GetTimestamp() - startTime) * 1000.0 / Stopwatch.Frequency);
}
