using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fable.Infrastructure.Repositories;

internal sealed class RefreshTokenRepository(FableContext context) : IRefreshTokenRepository
{
    private readonly FableContext _context = context;

    public Task CreateAsync(RefreshTokenEntity tokenEntity, CancellationToken cancellationToken)
    {
        _context.refreshTokens.Add(tokenEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RefreshTokenEntity?> RetrieveByToken(string token, CancellationToken cancellationToken)
    {
        return await _context.refreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.Token == token, cancellationToken);
    }

    public async Task<List<RefreshTokenEntity>> RetrieveAllTokensForUser(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.refreshTokens
            .Where(t => t.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public Task UpdateAsync(RefreshTokenEntity tokenEntity, CancellationToken cancellationToken)
    {
        EntityEntry entry = _context.refreshTokens.Attach(tokenEntity);
        entry.State = EntityState.Modified;
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateRangeAsync(IEnumerable<RefreshTokenEntity> tokenEntities, CancellationToken cancellationToken)
    {
        List<RefreshTokenEntity> tokens = tokenEntities.ToList();
        if (tokens.Count == 0)
            return Task.CompletedTask;

        foreach (RefreshTokenEntity token in tokens)
        {
            EntityEntry entry = _context.refreshTokens.Attach(token);
            entry.State = EntityState.Modified;
        }

        return _context.SaveChangesAsync(cancellationToken);
    }
}