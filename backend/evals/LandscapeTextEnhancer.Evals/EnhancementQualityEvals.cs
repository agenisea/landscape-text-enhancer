using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using OpenAI.Chat;
using LandscapeTextEnhancer.Core;
using LandscapeTextEnhancer.Core.Schemas;
using LandscapeTextEnhancer.Infrastructure.AI;

namespace LandscapeTextEnhancer.Evals;

/// <summary>
/// Real LLM evals — skipped without OPENAI_API_KEY.
/// Run manually: OPENAI_API_KEY=... dotnet test evals/LandscapeTextEnhancer.Evals --filter "Category=LlmRequired"
/// </summary>
[Trait("Category", "LlmRequired")]
public class EnhancementQualityEvals
{
    private static string? ApiKey => Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    private OpenAiLlmClient CreateClient()
    {
        var model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? AppConstants.DefaultModel;
        var openAiClient = new OpenAI.OpenAIClient(ApiKey!);
        var chatClient = openAiClient.GetChatClient(model);
        return new OpenAiLlmClient(chatClient, NullLogger<OpenAiLlmClient>.Instance);
    }

    [SkippableFact]
    public async Task Enhancement_Uses_Bullet_Format()
    {
        Skip.If(string.IsNullOrEmpty(ApiKey), "OPENAI_API_KEY not set");

        var client = CreateClient();
        var request = new LlmRequest(
            LandscapeTextEnhancer.Service.SystemPrompts.TextEnhancement,
            "got to site had to mow evrything weeds bad did edgin n cleanup cust happy",
            AppConstants.DefaultModel);

        var response = await client.CompleteAsync(request);

        response.Text.Should().Contain("- ", "output should contain bullet points");
        response.Text.Should().NotStartWith("Here", "output should not have a preamble");
    }

    [SkippableFact]
    public async Task Enhancement_Preserves_Facts()
    {
        Skip.If(string.IsNullOrEmpty(ApiKey), "OPENAI_API_KEY not set");

        var client = CreateClient();
        var request = new LlmRequest(
            LandscapeTextEnhancer.Service.SystemPrompts.TextEnhancement,
            "check spinkler system head 4 and 7 not working replace both test all zone working good leave invoice",
            AppConstants.DefaultModel);

        var response = await client.CompleteAsync(request);
        var text = response.Text.ToLowerInvariant();

        // All key facts should be preserved
        text.Should().Contain("sprinkler", "should correct 'spinkler' to 'sprinkler'");
        text.Should().Contain("4", "should preserve head number 4");
        text.Should().Contain("7", "should preserve head number 7");
        text.Should().Contain("invoice", "should preserve invoice mention");
    }
}
