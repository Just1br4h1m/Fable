using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Fable.Infrastructure.Repositories;

internal sealed class ConversationRepository: IConversationRepository
{
    private readonly FableContext _context;
    
    public ConversationRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(ConversationEntity conversationEntity, CancellationToken cancellationToken)
    {
        _context.conversations.Add(conversationEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(ConversationEntity conversationEntity, CancellationToken cancellationToken)
    {
        _context.conversations.Remove(conversationEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<ConversationEntity?> GetByIdAsync(string conversationId, CancellationToken cancellationToken)
    {
        return await _context.conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);
    }

    public async Task<ConversationEntity?> GetByRoomIdAsync(long roomId, CancellationToken cancellationToken)
    {
        return await _context.conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.RoomId == roomId, cancellationToken);
    }
}