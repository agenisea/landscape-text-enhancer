using LandscapeTextEnhancer.Core.Schemas;
using LandscapeTextEnhancer.Service;

namespace LandscapeTextEnhancer.Api;

/// <summary>
/// Catches BadHttpRequestException from ASP.NET model binding on enhance endpoints
/// and routes the request through the pipeline as empty input. The pipeline validates,
/// logs as ValidationError, and returns a typed error. No business logic in this class.
/// </summary>
public class MalformedRequestMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BadHttpRequestException) when (
            context.Request.Path.StartsWithSegments("/api/v1/enhancements")
            && context.Request.Method == "POST")
        {
            var pipeline = context.RequestServices.GetRequiredService<EnhancePipeline>();
            var result = await pipeline.RunAsync(new EnhanceRequest(""), context.RequestAborted);

            context.Response.StatusCode = 400;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new ErrorResponse(result.ErrorMessage!));
        }
    }
}
