using System.Text.Json;
using LandscapeTextEnhancer.Core.Entities;

namespace LandscapeTextEnhancer.Infrastructure.Data;

public static class SeedInteractions
{
    public static void Seed(EnhancerDbContext context, string dataDirectory)
    {
        if (context.Interactions.Any()) return;

        var jsonPath = Path.Combine(dataDirectory, "golden-interactions.json");
        if (!File.Exists(jsonPath)) return;

        var json = File.ReadAllText(jsonPath);
        var items = JsonSerializer.Deserialize<List<SeedItem>>(json, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        if (items is null) return;

        foreach (var item in items)
        {
            context.Interactions.Add(new Interaction
            {
                Id = item.Id,
                RawText = item.RawText,
                EnhancedText = item.EnhancedText,
                ErrorMessage = item.ErrorMessage,
                Outcome = Enum.Parse<InteractionOutcome>(item.Outcome),
                Model = item.Model,
                InputTokens = item.InputTokens,
                OutputTokens = item.OutputTokens,
                LatencyMs = item.LatencyMs,
                CreatedAt = item.CreatedAt
            });
        }

        context.SaveChanges();
    }

    private record SeedItem(
        string Id,
        string RawText,
        string? EnhancedText,
        string? ErrorMessage,
        string Outcome,
        string? Model,
        int? InputTokens,
        int? OutputTokens,
        int LatencyMs,
        DateTime CreatedAt);
}
