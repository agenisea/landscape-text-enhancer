using System.Runtime.CompilerServices;
using LandscapeTextEnhancer.Core;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Core.Schemas;

namespace LandscapeTextEnhancer.Infrastructure.AI;

/// <summary>
/// Concrete ILlmClient for when OPENAI_API_KEY is not configured.
/// Throws inside CompleteAsync/StreamAsync so the pipeline's try/catch
/// handles it — logged as LlmError, returned as 502.
/// Replaces the previous throwing DI lambda which caused unhandled 500s.
/// </summary>
public class UnavailableLlmClient : ILlmClient
{
    public string ProviderName => "unavailable";

    public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException(UserMessages.ApiKeyMissing);

#pragma warning disable CS1998 // Async method lacks 'await' — yield + throw requires async signature
#pragma warning disable CS0162 // Unreachable code — yield break is required for IAsyncEnumerable signature
    public async IAsyncEnumerable<LlmStreamChunk> StreamAsync(
        LlmRequest request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException(UserMessages.ApiKeyMissing);
        yield break;
    }
#pragma warning restore CS0162
#pragma warning restore CS1998
}
