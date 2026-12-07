using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fable.Infrastructure.Repositories;

internal sealed class UserRepository(
    FableContext context, 
    IHashingService hashingService) : IUserRepository
{
    private readonly IHashingService _hashingService = hashingService;

    public Task CreateAsync(UserEntity userEntity, CancellationToken cancellationToken)
    {
        context.users.Add(userEntity);
        return context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(UserEntity userEntity, CancellationToken cancellationToken)
    {
        context.users.Remove(userEntity);
        return context.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return context.users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId, cancellationToken);
    }

    public Task<UserEntity?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        return context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public Task<UserEntity?> GetByEmailHashAsync(string email, CancellationToken cancellationToken)
    {
        string emailHash = hashingService.ComputeDeterministicHash(email);
        
        return context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.EmailHash == emailHash, cancellationToken);
    }

    public Task<UserEntity?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        return context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken, cancellationToken);
    }

    public Task UpdateAsync(UserEntity userEntity, CancellationToken cancellationToken)
    {
        EntityEntry entry = context.users.Attach(userEntity);
        entry.State = EntityState.Modified;
        return context.SaveChangesAsync(cancellationToken);
    }
}