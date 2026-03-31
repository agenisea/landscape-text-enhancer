using Microsoft.EntityFrameworkCore;
using LandscapeTextEnhancer.Core.Entities;
using LandscapeTextEnhancer.Core.Interfaces;
using LandscapeTextEnhancer.Infrastructure.Data;

namespace LandscapeTextEnhancer.Infrastructure.Repositories;

public class InteractionRepository(EnhancerDbContext context) : IInteractionRepository
{
    public async Task AddAsync(Interaction interaction, CancellationToken cancellationToken = default)
    {
        context.Interactions.Add(interaction);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Interaction>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return await context.Interactions
            .OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return await context.Interactions.CountAsync(cancellationToken);
    }
}
