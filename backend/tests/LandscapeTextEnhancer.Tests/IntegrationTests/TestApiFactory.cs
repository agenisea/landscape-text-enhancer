using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Infrastructure.Data;
using LandscapeTextEnhancer.Tests.TestDoubles;

namespace LandscapeTextEnhancer.Tests.IntegrationTests;

public class TestApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private FakeLlmClient _fakeLlm = FakeLlmClient.WithResponse("Work completed:\n- Enhanced text");

    public FakeLlmClient FakeLlm => _fakeLlm;

    public void SetFakeLlm(FakeLlmClient fakeLlm) => _fakeLlm = fakeLlm;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // Remove production DbContext + LLM client
            services.RemoveAll<DbContextOptions<EnhancerDbContext>>();
            services.RemoveAll<ILlmClient>();

            // Shared in-memory SQLite (kept alive for test lifetime)
            services.AddDbContext<EnhancerDbContext>(options =>
                options.UseSqlite(_connection));

            // FakeLlmClient
            services.AddSingleton<ILlmClient>(_fakeLlm);
        });
    }

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        // Force creation so ConfigureWebHost has registered the DbContext
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EnhancerDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public new async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        await base.DisposeAsync();
    }
}
