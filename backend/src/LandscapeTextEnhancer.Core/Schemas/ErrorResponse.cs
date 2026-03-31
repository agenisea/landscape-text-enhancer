namespace LandscapeTextEnhancer.Core.Schemas;

public record ErrorResponse(string Error);

public record PiiErrorResponse(string Error, List<string> PiiTypesDetected);

public record LlmErrorResponse(string Error);
