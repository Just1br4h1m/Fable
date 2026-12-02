using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fable.Infrastructure.Repositories;

internal sealed class RoomRepository: IRoomRepository
{
    private readonly FableContext _context;
    
    public RoomRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(RoomEntity room, CancellationToken cancellationToken)
    {
        _context.rooms.Add(room);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<RoomEntity?> GetAsync(long roomId, CancellationToken cancellationToken)
    {
        return await _context.rooms
            .AsNoTracking()
            .Include(r => r.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken);
    }

    public Task UpdateAsync(RoomEntity room, CancellationToken cancellationToken)
    {
        EntityEntry entry = _context.rooms.Attach(room);
        entry.State = EntityState.Modified;
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(RoomEntity room, CancellationToken cancellationToken)
    {
        _context.rooms.Remove(room);
        return _context.SaveChangesAsync(cancellationToken);
    }
}