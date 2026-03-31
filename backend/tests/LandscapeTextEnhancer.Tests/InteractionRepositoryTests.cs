using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using LandscapeTextEnhancer.Core.Entities;
using LandscapeTextEnhancer.Infrastructure.Data;
using LandscapeTextEnhancer.Infrastructure.Repositories;

namespace LandscapeTextEnhancer.Tests;

public class InteractionRepositoryTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private EnhancerDbContext _context = null!;
    private InteractionRepository _repo = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<EnhancerDbContext>()
            .UseSqlite(_connection).Options;
        _context = new EnhancerDbContext(options);
        await _context.Database.EnsureCreatedAsync();
        _repo = new InteractionRepository(_context);
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task AddAsync_PersistsAndIsRetrievable()
    {
        var interaction = new Interaction
        {
            RawText = "test input",
            Outcome = InteractionOutcome.Success,
            EnhancedText = "- Test output",
            LatencyMs = 100
        };

        await _repo.AddAsync(interaction);
        var count = await _repo.CountAsync();
        count.Should().Be(1);

        var items = await _repo.GetPagedAsync(1, 10);
        items.Should().HaveCount(1);
        items[0].RawText.Should().Be("test input");
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsCorrectPage()
    {
        for (int i = 0; i < 7; i++)
        {
            await _repo.AddAsync(new Interaction
            {
                RawText = $"input {i}",
                Outcome = InteractionOutcome.Success,
                LatencyMs = i,
                CreatedAt = DateTime.UtcNow.AddMinutes(i)
            });
        }

        var page1 = await _repo.GetPagedAsync(1, 3);
        var page2 = await _repo.GetPagedAsync(2, 3);
        var page3 = await _repo.GetPagedAsync(3, 3);

        page1.Should().HaveCount(3);
        page2.Should().HaveCount(3);
        page3.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetPagedAsync_OrdersByCreatedAtDesc()
    {
        await _repo.AddAsync(new Interaction
        {
            RawText = "older",
            Outcome = InteractionOutcome.Success,
            LatencyMs = 1,
            CreatedAt = DateTime.UtcNow.AddHours(-1)
        });
        await _repo.AddAsync(new Interaction
        {
            RawText = "newer",
            Outcome = InteractionOutcome.Success,
            LatencyMs = 1,
            CreatedAt = DateTime.UtcNow
        });

        var items = await _repo.GetPagedAsync(1, 10);
        items[0].RawText.Should().Be("newer");
        items[1].RawText.Should().Be("older");
    }

    [Fact]
    public async Task CountAsync_ReturnsCorrectCount()
    {
        (await _repo.CountAsync()).Should().Be(0);

        await _repo.AddAsync(new Interaction
        {
            RawText = "test", Outcome = InteractionOutcome.Success, LatencyMs = 1
        });
        await _repo.AddAsync(new Interaction
        {
            RawText = "test2", Outcome = InteractionOutcome.ValidationError, LatencyMs = 1
        });

        (await _repo.CountAsync()).Should().Be(2);
    }
}
