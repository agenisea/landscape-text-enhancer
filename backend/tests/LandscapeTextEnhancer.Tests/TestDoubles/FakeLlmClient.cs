using System.Runtime.CompilerServices;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Core.Schemas;

namespace LandscapeTextEnhancer.Tests.TestDoubles;

public class FakeLlmClient : ILlmClient
{
    private readonly LlmResponse? _response;
    private readonly Exception? _error;
    public string ProviderName => "fake";
    public List<LlmRequest> CapturedRequests { get; } = [];

    private FakeLlmClient(LlmResponse? response, Exception? error)
    {
        _response = response;
        _error = error;
    }

    public static FakeLlmClient WithResponse(string text, int inputTokens = 100, int outputTokens = 50) => new(
        new LlmResponse(text, "fake-model", inputTokens, outputTokens), null);

    public static FakeLlmClient WithError(Exception ex) => new(null, ex);

    public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
    {
        CapturedRequests.Add(request);
        if (_error is not null) throw _error;
        return Task.FromResult(_response!);
    }

    public async IAsyncEnumerable<LlmStreamChunk> StreamAsync(
        LlmRequest request, [EnumeratorCancellation] CancellationToken ct = default)
    {
        CapturedRequests.Add(request);
        if (_error is not null) throw _error;

        var words = _response!.Text.Split(' ');
        foreach (var word in words)
        {
            await Task.Delay(1, ct);
            yield return new LlmStreamChunk(word + " ", false);
        }

        yield return new LlmStreamChunk("", true, _response.Model,
            _response.InputTokens, _response.OutputTokens);
    }
}
