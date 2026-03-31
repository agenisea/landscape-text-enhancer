using LandscapeTextEnhancer.Core.Entities;

namespace LandscapeTextEnhancer.Core.Schemas;

public record HistoryResponse(
    IReadOnlyList<HistoryItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public record HistoryItem(
    string RawText,
    string? EnhancedText,
    string? ErrorMessage,
    string Outcome,
    string? Model,
    int? InputTokens,
    int? OutputTokens,
    int LatencyMs,
    DateTime CreatedAt)
{
public static HistoryItem FromEntity(Interaction entity) => new(
        entity.RawText,
        entity.EnhancedText,
        entity.ErrorMessage,
        entity.Outcome.ToString(),
        entity.Model,
        entity.InputTokens,
        entity.OutputTokens,
        entity.LatencyMs,
        entity.CreatedAt);
}
