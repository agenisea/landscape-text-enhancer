using LandscapeTextEnhancer.Core.Schemas;

namespace LandscapeTextEnhancer.Core.Interfaces;

public interface ILlmClient
{
    string ProviderName { get; }
    Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default);
    IAsyncEnumerable<LlmStreamChunk> StreamAsync(LlmRequest request, CancellationToken cancellationToken = default);
}
