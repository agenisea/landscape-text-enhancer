using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using LandscapeTextEnhancer.Core;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Core.Schemas;

namespace LandscapeTextEnhancer.Infrastructure.AI;

public class OpenAiLlmClient(ChatClient chatClient, ILogger<OpenAiLlmClient> logger) : ILlmClient
{
    public string ProviderName => "openai";

    public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(request.SystemPrompt),
            new UserChatMessage(request.UserMessage)
        };

        var options = new ChatCompletionOptions
        {
            MaxOutputTokenCount = request.MaxTokens,
            Temperature = AppConstants.Temperature
        };

        var completion = await chatClient.CompleteChatAsync(messages, options, cancellationToken);
        var result = completion.Value;

        logger.LogInformation(
            "LLM call: model={Model}, tokens={Input}/{Output}",
            result.Model, result.Usage.InputTokenCount, result.Usage.OutputTokenCount);

        return new LlmResponse(
            result.Content[0].Text,
            result.Model,
            result.Usage.InputTokenCount,
            result.Usage.OutputTokenCount);
    }

    public async IAsyncEnumerable<LlmStreamChunk> StreamAsync(
        LlmRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(request.SystemPrompt),
            new UserChatMessage(request.UserMessage)
        };

        var options = new ChatCompletionOptions
        {
            MaxOutputTokenCount = request.MaxTokens,
            Temperature = AppConstants.Temperature
        };

        var updates = chatClient.CompleteChatStreamingAsync(messages, options, cancellationToken);

        string? model = null;
        int? inputTokens = null;
        int? outputTokens = null;

        await foreach (var update in updates.WithCancellation(cancellationToken))
        {
            // Capture model from first update
            if (model is null && update.Model is not null)
                model = update.Model;

            // Capture usage from final update
            if (update.Usage is not null)
            {
                inputTokens = update.Usage.InputTokenCount;
                outputTokens = update.Usage.OutputTokenCount;
            }

            // Yield content deltas
            foreach (var part in update.ContentUpdate)
            {
                if (!string.IsNullOrEmpty(part.Text))
                {
                    yield return new LlmStreamChunk(part.Text, false);
                }
            }
        }

        // Final chunk with metadata
        yield return new LlmStreamChunk("", true, model, inputTokens, outputTokens);

        logger.LogInformation(
            "LLM stream complete: model={Model}, tokens={Input}/{Output}",
            model, inputTokens, outputTokens);
    }
}
