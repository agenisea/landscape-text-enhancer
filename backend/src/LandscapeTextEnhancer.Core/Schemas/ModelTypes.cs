namespace LandscapeTextEnhancer.Core.Schemas;

public record LlmRequest(string SystemPrompt, string UserMessage, string Model, int MaxTokens = 1024);

public record LlmResponse(string Text, string Model, int InputTokens, int OutputTokens);

public record LlmStreamChunk(string Text, bool IsComplete, string? Model = null, int? InputTokens = null, int? OutputTokens = null);

