using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Fable.Infrastructure.Repositories;

internal sealed class MemberRepository: IMemberRepository
{
    private readonly FableContext _context;
    
    public MemberRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(MemberEntity memberEntity, CancellationToken cancellationToken)
    {
        _context.members.Add(memberEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(MemberEntity memberEntity, CancellationToken cancellationToken)
    {
        _context.members.Remove(memberEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<MemberEntity?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        return await _context.members
            .AsNoTracking()
            .Include(m => m.User)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public Task<bool> IsMemberAsync(long memberId, long roomId, CancellationToken cancellationToken)
    {
        return _context.members
            .AsNoTracking()
            .Where(m => m.Id == memberId && m.RoomId == roomId)
            .AnyAsync(cancellationToken);
    }
}