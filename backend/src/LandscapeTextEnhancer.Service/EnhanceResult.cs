using LandscapeTextEnhancer.Core.Entities;

namespace LandscapeTextEnhancer.Service;

public class EnhanceResult
{
    // Shared fields — DB column order: enhanced_text, error_message, outcome, model, input_tokens, output_tokens, latency_ms
    public string? EnhancedText { get; private init; }
    public string? ErrorMessage { get; private init; }
    public InteractionOutcome Outcome { get; private init; }
    public string? Model { get; private init; }
    public int? InputTokens { get; private init; }
    public int? OutputTokens { get; private init; }
    public int LatencyMs { get; private init; }
    // Pipeline-only fields (not in DB)
    public string? InteractionId { get; private init; }
    public List<string>? PiiTypes { get; private init; }

    public static EnhanceResult Ok(string enhancedText, string model,
        int inputTokens, int outputTokens, int latencyMs, string interactionId) => new()
    {
        EnhancedText = enhancedText,
        Outcome = InteractionOutcome.Success,
        Model = model,
        InputTokens = inputTokens,
        OutputTokens = outputTokens,
        LatencyMs = latencyMs,
        InteractionId = interactionId
    };

    public static EnhanceResult ValidationFailure(string error, string interactionId) => new()
    {
        ErrorMessage = error,
        Outcome = InteractionOutcome.ValidationError,
        InteractionId = interactionId
    };

    public static EnhanceResult PiiRejection(string error, List<string> piiTypes, string interactionId) => new()
    {
        ErrorMessage = error,
        Outcome = InteractionOutcome.PiiRejected,
        PiiTypes = piiTypes,
        InteractionId = interactionId
    };

    public static EnhanceResult LlmFailure(string error, string interactionId) => new()
    {
        ErrorMessage = error,
        Outcome = InteractionOutcome.LlmError,
        InteractionId = interactionId
    };
}
