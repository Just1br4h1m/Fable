using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Fable.Infrastructure.Repositories;

internal sealed class UserBoardRepository: IUserBoardRepository
{
    private readonly FableContext _context;
    
    public UserBoardRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(UserBoardEntity userBoardEntity, CancellationToken cancellationToken)
    {
        _context.userBoards.Add(userBoardEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(UserBoardEntity userBoardEntity, CancellationToken cancellationToken)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserBoardEntity?> RetrieveAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.userBoards
            .Include(u => u.University)
            .Include(u => u.User)
            .SingleOrDefaultAsync(b => b.UserId == userId, cancellationToken);
    }

    public async Task<UserBoardEntity?> RetrieveByBoardIdAsync(long boardId, CancellationToken cancellationToken)
    {
        return await _context.userBoards
            .Include(u => u.University)
            .Include(u => u.User)
            .SingleOrDefaultAsync(b => b.Id == boardId, cancellationToken);
    }
}