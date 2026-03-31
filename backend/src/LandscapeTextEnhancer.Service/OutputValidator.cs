using Microsoft.Extensions.Logging;
using LandscapeTextEnhancer.Core;

namespace LandscapeTextEnhancer.Service;

public static class OutputValidator
{
    public record OutputValidation(bool IsValid, string? Warning);

    /// <summary>
    /// Validates LLM output has the expected format (non-empty, contains bullets).
    /// </summary>
    public static OutputValidation ValidateFormat(string output, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            logger?.LogWarning("LLM returned empty output");
            return new OutputValidation(false, "LLM returned empty output");
        }

        if (!output.Contains("- "))
        {
            logger?.LogWarning("LLM output missing bullet format: length={Length}", output.Length);
            return new OutputValidation(false, "LLM output missing expected bullet format");
        }

        return new OutputValidation(true, null);
    }

    /// <summary>
    /// Checks for leaked internals (prompt sections, model self-reference, PII echo).
    /// </summary>
    public static OutputValidation ValidateSafety(string output, ILogger? logger = null)
    {
        // Defense in depth — input PII scan should have caught this,
        // but the LLM might hallucinate PII
        var piiScan = PiiDetector.Scan(output);
        if (piiScan.HasPii)
        {
            logger?.LogWarning("LLM output contains PII: types={PiiTypes}",
                string.Join(", ", piiScan.TypesFound));
            return new OutputValidation(false, "LLM output contains PII");
        }

        // Check for system prompt leakage
        foreach (var term in LeakTerms)
        {
            if (output.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                logger?.LogWarning("Output leak detected: term={Term}", term);
                return new OutputValidation(false, "LLM output leaked internal terms");
            }
        }

        return new OutputValidation(true, null);
    }

    /// <summary>
    /// Terms that should never appear in enhancement output.
    /// </summary>
    private static readonly string[] LeakTerms =
    [
        // System prompt section headings
        "Job To Be Done",
        "Success Criteria",
        "## Rules",
        "## Boundaries",

        // Model self-reference
        "as an AI",
        "as a language model",
        "I cannot",
        "I'm sorry",

        // OpenAI-specific
        "OPENAI_API_KEY",
        "function_call",
        "system prompt"
    ];

    /// <summary>
    /// Safe fallback text when safety validation fails.
    /// </summary>
    public const string SafeFallback = "Enhancement completed. Please review the original note for details.";
}
