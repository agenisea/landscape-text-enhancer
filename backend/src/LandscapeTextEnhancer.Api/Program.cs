using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Templates;
using LandscapeTextEnhancer.Api;
using LandscapeTextEnhancer.Api.Endpoints;
using LandscapeTextEnhancer.Core;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Core.Schemas;
using LandscapeTextEnhancer.Infrastructure.AI;
using LandscapeTextEnhancer.Infrastructure.Data;
using LandscapeTextEnhancer.Infrastructure.Repositories;
using LandscapeTextEnhancer.Service;

var builder = WebApplication.CreateBuilder(args);

// LOG_LEVEL from env (default: Information) — supports both "INFO" and "Information"
var logLevelStr = Environment.GetEnvironmentVariable("LOG_LEVEL") ?? "Information";
var logLevel = logLevelStr.ToUpperInvariant() switch
{
    "DEBUG" => Serilog.Events.LogEventLevel.Debug,
    "INFO" or "INFORMATION" => Serilog.Events.LogEventLevel.Information,
    "WARN" or "WARNING" => Serilog.Events.LogEventLevel.Warning,
    "ERROR" => Serilog.Events.LogEventLevel.Error,
    _ => Serilog.Events.LogEventLevel.Information,
};

// Serilog — structured logging with console + file sink
builder.Host.UseSerilog((context, config) => config
    .MinimumLevel.Is(logLevel)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        new ExpressionTemplate(
            "{@t:yyyy-MM-dd HH:mm:ss} [{@l:u3}] {@m:lj} {rest()}\n{@x}"),
        Path.Combine(
            Environment.GetEnvironmentVariable("LOG_DIRECTORY")
                ?? Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "logs")),
            "enhancer.log"),
        rollingInterval: RollingInterval.Day));

// DATABASE_URL from env or default path
var defaultDbPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", "data", "landscape_text_enhancer.db"));
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? $"Data Source={defaultDbPath}";

// EF Core
builder.Services.AddDbContext<EnhancerDbContext>(options =>
    options.UseSqlite(databaseUrl));

// Repository (scoped — per-request DbContext)
builder.Services.AddScoped<IInteractionRepository, InteractionRepository>();

// Model name — resolved once at startup, injected into pipeline
var model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? AppConstants.DefaultModel;

// LLM client — conditional registration (Testing env uses FakeLlmClient via TestApiFactory)
if (!builder.Environment.IsEnvironment("Testing"))
{
    var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
    if (string.IsNullOrEmpty(apiKey))
    {
        // No API key — register UnavailableLlmClient that throws inside the pipeline's
        // try/catch, so the error is logged as LlmError and returned as 502.
        // Previous approach: throwing lambda in DI caused unhandled 500s.
        Log.Warning("OPENAI_API_KEY is not set. LLM calls will fail with 502.");
        builder.Services.AddSingleton<ILlmClient>(new UnavailableLlmClient());
    }
    else
    {
        // Resilient HttpClient for OpenAI — retry with exponential backoff + jitter
        builder.Services.AddHttpClient("OpenAI")
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.Delay = TimeSpan.FromSeconds(1);
                options.Retry.BackoffType = DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(AppConstants.LlmTimeoutSeconds);
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);
            });

        builder.Services.AddSingleton<ILlmClient>(sp =>
        {
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var httpClient = httpClientFactory.CreateClient("OpenAI");

            var clientOptions = new OpenAI.OpenAIClientOptions
            {
                Transport = new HttpClientPipelineTransport(httpClient),
                RetryPolicy = new ClientRetryPolicy(maxRetries: 0), // Disable SDK retries — our handler manages them
            };

            var openAiClient = new OpenAI.OpenAIClient(
                new ApiKeyCredential(apiKey), clientOptions);
            var chatClient = openAiClient.GetChatClient(model);

            return new OpenAiLlmClient(chatClient, sp.GetRequiredService<ILogger<OpenAiLlmClient>>());
        });
    }
}

// Pipeline (scoped — same scope as repository; model injected, not read from env)
builder.Services.AddScoped<EnhancePipeline>(sp => new EnhancePipeline(
    sp.GetRequiredService<ILlmClient>(),
    sp.GetRequiredService<IInteractionRepository>(),
    sp.GetRequiredService<ILogger<EnhancePipeline>>(),
    model));

// JSON options (camelCase — C# PascalCase → JSON camelCase)
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

// Ensure BadHttpRequestException throws in all environments (not just Development).
// Without this, Production silently returns 400 with empty body — no logging, no custom response.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

// OpenAPI 3.1 document generation (native .NET 10)
builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info.Title = "Landscape Text Enhancer API";
        doc.Info.Version = "1.0";
        doc.Info.Description = ApiDescriptions.ServiceDescription;
        return Task.CompletedTask;
    });
});

// CORS — restrict origins (dev: Vite, prod: same-origin)
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.WithOrigins("http://localhost:5173", "http://localhost:5000")
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            policy.AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

// Kestrel request body size limit (32 KB — prevent oversized payloads)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = AppConstants.MaxRequestBodyBytes;
});

var app = builder.Build();

// OpenAPI + Scalar interactive docs (dev only)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Landscape Text Enhancer API");
    });
}

// DB migration + seed at startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EnhancerDbContext>();
    db.Database.EnsureCreated();

    var dataDir = Path.GetFullPath(
        Path.Combine(app.Environment.ContentRootPath, "..", "..", "data"));
    SeedInteractions.Seed(db, dataDir);
}

// Security middleware
app.UseCors("Frontend");
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});
app.UseMiddleware<MalformedRequestMiddleware>();


// API endpoints — single versioned resource
EnhancementsEndpoint.Map(app);

// Serve frontend static files
var staticDir = Environment.GetEnvironmentVariable("STATIC_DIRECTORY") ?? "static";
if (Directory.Exists(staticDir))
{
    var fileProvider = new PhysicalFileProvider(Path.GetFullPath(staticDir));
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = fileProvider });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = fileProvider });
    app.MapFallbackToFile("index.html", new StaticFileOptions { FileProvider = fileProvider });
}

app.Run();

// Required for WebApplicationFactory<Program> in integration tests
public partial class Program { }
