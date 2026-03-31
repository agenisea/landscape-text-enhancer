namespace LandscapeTextEnhancer.Core.Schemas;

public record EnhanceResponse(
    string EnhancedText,
    string Model,
    int InputTokens,
    int OutputTokens,
    int LatencyMs);
