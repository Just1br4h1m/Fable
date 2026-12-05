using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fable.Infrastructure.Repositories;

internal sealed class UserInterestRepository: IUserInterestRepository
{
    private readonly FableContext _context;
    
    public UserInterestRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(UserInterestEntity userInterest, CancellationToken cancellationToken)
    {
        _context.userInterests.Add(userInterest);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(UserInterestEntity userInterest, CancellationToken cancellationToken)
    {
        EntityEntry entry = _context.userInterests.Attach(userInterest);
        entry.State = EntityState.Modified;
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(UserInterestEntity userInterest, CancellationToken cancellationToken)
    {
        _context.userInterests.Remove(userInterest);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserInterestEntity?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.userInterests
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<UserInterestEntity>> GetAllInterestsForBoardAsync(long boardId, CancellationToken cancellationToken)
    {
        return await _context.userInterests
            .AsNoTracking()
            .Where(u => u.UserBoardId == boardId)
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceForBoardAsync(
        long boardId,
        IReadOnlyCollection<UserInterestEntity> interests,
        CancellationToken cancellationToken)
    {
        List<UserInterestEntity> existingInterests = await _context.userInterests
            .Where(interest => interest.UserBoardId == boardId)
            .ToListAsync(cancellationToken);

        _context.userInterests.RemoveRange(existingInterests);
        _context.userInterests.AddRange(interests);
        await _context.SaveChangesAsync(cancellationToken);
    }
}