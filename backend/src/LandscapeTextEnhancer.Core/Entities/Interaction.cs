namespace LandscapeTextEnhancer.Core.Entities;

public class Interaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string RawText { get; set; } = string.Empty;
    public string? EnhancedText { get; set; }
    public string? ErrorMessage { get; set; }
    public InteractionOutcome Outcome { get; set; }
    public string? Model { get; set; }
    public int? InputTokens { get; set; }
    public int? OutputTokens { get; set; }
    public int LatencyMs { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
