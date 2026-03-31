namespace LandscapeTextEnhancer.Core.Entities;

public enum InteractionOutcome
{
    Success,
    LlmError,
    ValidationError,
    PiiRejected
}
