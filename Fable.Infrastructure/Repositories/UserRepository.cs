using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fable.Infrastructure.Repositories;

internal sealed class UserRepository: IUserRepository
{
    private readonly FableContext _context;
    
    public UserRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(UserEntity userEntity, CancellationToken cancellationToken)
    {
        _context.users.Add(userEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(UserEntity userEntity, CancellationToken cancellationToken)
    {
        _context.users.Remove(userEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _context.users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId, cancellationToken);
    }

    public Task<UserEntity?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public Task<UserEntity?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return _context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    public Task<UserEntity?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        return _context.users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken, cancellationToken);
    }

    public Task UpdateAsync(UserEntity userEntity, CancellationToken cancellationToken)
    {
        EntityEntry entry = _context.users.Attach(userEntity);
        entry.State = EntityState.Modified;
        return _context.SaveChangesAsync(cancellationToken);
    }
}