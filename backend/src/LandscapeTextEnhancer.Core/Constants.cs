namespace LandscapeTextEnhancer.Core;

public static class AppConstants
{
    // Input validation
    public const int MaxTextLength = 5000;
    public const int MinTextLength = 1;

    // LLM defaults
    public const int MaxTokens = 1024;
    public const float Temperature = 0.2f;
    public const int LlmTimeoutSeconds = 30;
    public const string DefaultModel = "gpt-4o-mini";

    // History pagination
    public const int DefaultPageSize = 5;
    public const int MinPageSize = 1;
    public const int MaxPageSize = 100;
    public const int MinPage = 1;

    // Kestrel
    public const int MaxRequestBodyBytes = 32 * 1024;  // 32 KB

    // Golden dataset
    public const string GoldenDataPath = "data/golden-interactions.json";
}

public static class UserMessages
{
    public const string TextRequired = "Text is required and must be between 1 and 5000 characters.";
    public const string PiiDetected = "Input contains personally identifiable information ({0}). Please remove PII before submitting.";
    public const string LlmUnavailable = "The text enhancement service is temporarily unavailable. Please try again.";
    public const string InvalidPage = "Page must be >= 1 and pageSize must be between 1 and 100.";
    public const string ApiKeyMissing = "OPENAI_API_KEY is required. Copy .env.example to .env and set your key.";

    // SSE progress messages — user-friendly status updates shown in the UI
    public const string StatusValidating = "Validating your input...";
    public const string StatusScanningPii = "Checking for sensitive information...";
    public const string StatusEnhancing = "Enhancing your text with AI...";
    public const string StatusValidatingOutput = "Reviewing enhancement quality...";
    public const string StatusComplete = "Enhancement complete!";
}
