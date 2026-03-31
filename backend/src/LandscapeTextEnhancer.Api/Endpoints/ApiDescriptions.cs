namespace LandscapeTextEnhancer.Api.Endpoints;

/// <summary>
/// OpenAPI descriptions for Scalar interactive docs.
/// Kept separate from endpoint registration for readability.
/// </summary>
public static class ApiDescriptions
{
    public const string ServiceDescription =
        "AI-powered text enhancement microservice for a landscaping company. " +
        "Takes raw, informal field technician notes (broken English, voice-to-text dictation, abbreviations) " +
        "and returns polished, professional bulleted summaries using an LLM, " +
        "organized in a fixed category order: Site conditions → Work completed → Materials/equipment → Outcome/Follow-up. " +
        "Every interaction (success or failure) is logged to SQLite for auditability.\n\n" +
        "**Example input:**\n" +
        "> got to site had to mow evrything weeds bad did edgin n cleanup cust happy need come bak nxt wk for fertilizer\n\n" +
        "**Example output:**\n" +
        "> Site conditions:\n> - Weeds were prevalent throughout the property\n>\n" +
        "> Work completed:\n> - Mowed the entire area\n> - Edged around the property\n> - Performed debris cleanup\n>\n" +
        "> Outcome/Follow-up:\n> - Customer was happy with the work\n> - Returning next week for fertilizer application";

    public const string CreateEnhancement =
        "Takes raw, informal field technician notes and returns a polished, professional bulleted summary using an LLM. " +
        "Output is organized into categories in a fixed order: Site conditions → Work completed → Materials/equipment → Outcome/Follow-up (only categories with content are included). " +
        "Input is validated for length and scanned for PII before reaching the model.\n\n" +
        "**Example request body:**\n```json\n{\n  \"text\": \"got to site had to mow evrything weeds bad did edgin n cleanup cust happy\"\n}\n```\n\n" +
        "**Example 200 response:**\n```json\n{\n  \"enhancedText\": \"Site conditions:\\n- Weeds throughout\\n\\nWork completed:\\n- Full mow\\n- Edging\\n- Cleanup\\n\\nOutcome:\\n- Customer satisfied\",\n  \"model\": \"gpt-4o-mini\",\n  \"inputTokens\": 187,\n  \"outputTokens\": 94,\n  \"latencyMs\": 1243\n}\n```\n\n" +
        "**400 response (validation error):**\n```json\n{\n  \"error\": \"Text is required and must be between 1 and 5000 characters.\"\n}\n```\n\n" +
        "**422 response (PII detected):**\n```json\n{\n  \"error\": \"Input contains personally identifiable information (email, phone).\",\n  \"piiTypesDetected\": [\"email\", \"phone\"]\n}\n```\n\n" +
        "**502 response (LLM failure):**\n```json\n{\n  \"error\": \"The text enhancement service is temporarily unavailable. Please try again.\"\n}\n```";

    public const string CreateEnhancementStream =
        "Same as POST / but returns Server-Sent Events with progressive pipeline status.\n\n" +
        "**SSE event flow:**\n```text\nevent: status\ndata: {\"message\":\"Validating your input...\"}\n\nevent: status\ndata: {\"message\":\"Checking for sensitive information...\"}\n\nevent: status\ndata: {\"message\":\"Enhancing your text with AI...\"}\n\nevent: chunk\ndata: {\"text\":\"Site conditions:\\n\"}\n\nevent: chunk\ndata: {\"text\":\"- Weeds throughout\\n\"}\n\nevent: status\ndata: {\"message\":\"Reviewing enhancement quality...\"}\n\nevent: complete\ndata: {\"enhancedText\":\"...\",\"model\":\"gpt-4o-mini\",\"inputTokens\":187,\"outputTokens\":94,\"latencyMs\":1243}\n\nOn error:\n\nevent: error\ndata: {\"error\":\"Input contains personally identifiable information (email).\"}\n```";

    public const string ListEnhancements =
        "Returns a paginated list of all past enhancement interactions (successes and failures) ordered by most recent first.\n\n" +
        "**Example response:**\n```json\n{\n  \"items\": [\n    {\n      \"rawText\": \"got to site had to mow evrything...\",\n      \"enhancedText\": \"Site conditions:\\n- Weeds throughout...\",\n      \"errorMessage\": null,\n      \"outcome\": \"Success\",\n      \"model\": \"gpt-4o-mini\",\n      \"inputTokens\": 187,\n      \"outputTokens\": 94,\n      \"latencyMs\": 1243,\n      \"createdAt\": \"2026-03-29T10:15:00Z\"\n    }\n  ],\n  \"page\": 1,\n  \"pageSize\": 5,\n  \"totalCount\": 7,\n  \"totalPages\": 2\n}\n```";
}
