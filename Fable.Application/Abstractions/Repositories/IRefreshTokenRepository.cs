using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IRefreshTokenRepository
{
    Task CreateAsync(RefreshTokenEntity tokenEntity, CancellationToken cancellationToken);
    Task<RefreshTokenEntity?> RetrieveByToken(string token, CancellationToken cancellationToken);
    Task<List<RefreshTokenEntity>> RetrieveAllTokensForUser(Guid userId, CancellationToken cancellationToken);
    Task UpdateAsync(RefreshTokenEntity tokenEntity, CancellationToken cancellationToken);
    Task UpdateRangeAsync(IEnumerable<RefreshTokenEntity> tokenEntities, CancellationToken cancellationToken);
}