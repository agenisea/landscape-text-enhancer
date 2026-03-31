using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using LandscapeTextEnhancer.Core;
using LandscapeTextEnhancer.Core.Entities;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Core.Schemas;
using LandscapeTextEnhancer.Service;

namespace LandscapeTextEnhancer.Api.Endpoints;

/// <summary>
/// /api/v1/enhancements — RESTful resource endpoint.
/// POST /        → create enhancement (JSON response)
/// POST /stream  → create enhancement (SSE with progress messages)
/// GET  /        → list past enhancements (history + pagination)
/// </summary>
public static class EnhancementsEndpoint
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/enhancements")
            .WithTags("Enhancements");

        group.MapPost("/", HandleCreateAsync)
            .WithName("CreateEnhancement")
            .WithSummary("/api/v1/enhancements")
            .WithDescription(ApiDescriptions.CreateEnhancement)
            .Produces<EnhanceResponse>(200)
            .Produces<ErrorResponse>(400)
            .Produces<PiiErrorResponse>(422)
            .Produces<LlmErrorResponse>(502);

        group.MapPost("/stream", HandleStreamAsync)
            .WithName("CreateEnhancementStream")
            .WithSummary("/api/v1/enhancements/stream")
            .WithDescription(ApiDescriptions.CreateEnhancementStream)
            .Produces(200, contentType: "text/event-stream");

        group.MapGet("/", HandleListAsync)
            .WithName("ListEnhancements")
            .WithSummary("/api/v1/enhancements")
            .WithDescription(ApiDescriptions.ListEnhancements)
            .Produces<HistoryResponse>(200)
            .Produces<ErrorResponse>(400);
    }

    /// <summary>
    /// POST /api/v1/enhancements — JSON request/response.
    /// </summary>
    private static async Task<IResult> HandleCreateAsync(
        EnhanceRequest body, EnhancePipeline pipeline, CancellationToken ct)
    {
        var result = await pipeline.RunAsync(body, ct);

        return result.Outcome switch
        {
            InteractionOutcome.Success => Results.Ok(new EnhanceResponse(
                result.EnhancedText!, result.Model!, result.InputTokens!.Value,
                result.OutputTokens!.Value, result.LatencyMs)),
            InteractionOutcome.ValidationError => Results.BadRequest(
                new ErrorResponse(result.ErrorMessage!)),
            InteractionOutcome.PiiRejected => Results.UnprocessableEntity(
                new PiiErrorResponse(result.ErrorMessage!, result.PiiTypes!)),
            _ => Results.Json(
                new LlmErrorResponse(result.ErrorMessage!),
                statusCode: 502),
        };
    }

    /// <summary>
    /// POST /api/v1/enhancements/stream — SSE streaming.
    /// Callback pattern: pipeline emits events → Channel → ServerSentEvents.
    /// </summary>
    private static IResult HandleStreamAsync(
        HttpContext httpContext, EnhanceRequest body, EnhancePipeline pipeline)
    {
        var ct = httpContext.RequestAborted;
        var channel = Channel.CreateUnbounded<SseItem<string>>();

        _ = Task.Run(async () =>
        {
            try
            {
                await pipeline.StreamAsync(body.Text,
                    (eventType, data) => WriteSse(channel.Writer, eventType, data), ct);
            }
            finally
            {
                channel.Writer.Complete();
            }
        }, ct);

        return Results.ServerSentEvents(ReadSseItems(channel.Reader, ct));
    }

    /// <summary>
    /// GET /api/v1/enhancements?page=1&amp;pageSize=5 — paginated history.
    /// </summary>
    private static async Task<IResult> HandleListAsync(
        IInteractionRepository repository,
        int page = AppConstants.MinPage,
        int pageSize = AppConstants.DefaultPageSize,
        CancellationToken ct = default)
    {
        if (page < AppConstants.MinPage || pageSize < AppConstants.MinPageSize || pageSize > AppConstants.MaxPageSize)
            return Results.BadRequest(new ErrorResponse(UserMessages.InvalidPage));

        var totalCount = await repository.CountAsync(ct);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var items = await repository.GetPagedAsync(page, pageSize, ct);

        var historyItems = items.Select(HistoryItem.FromEntity).ToList();

        return Results.Ok(new HistoryResponse(historyItems, page, pageSize, totalCount, totalPages));
    }

    private static void WriteSse(ChannelWriter<SseItem<string>> writer, string eventType, object data)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        writer.TryWrite(new SseItem<string>(json, eventType));
    }

    private static async IAsyncEnumerable<SseItem<string>> ReadSseItems(
        ChannelReader<SseItem<string>> reader,
        [EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var item in reader.ReadAllAsync(ct))
        {
            yield return item;
        }
    }
}
