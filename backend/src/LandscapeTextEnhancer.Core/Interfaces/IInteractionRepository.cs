using LandscapeTextEnhancer.Core.Entities;

namespace LandscapeTextEnhancer.Core.Interfaces;

public interface IInteractionRepository
{
    Task AddAsync(Interaction interaction, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Interaction>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
