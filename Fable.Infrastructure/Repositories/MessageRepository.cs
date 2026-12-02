using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Fable.Infrastructure.Repositories;

internal sealed class MessageRepository: IMessageRepository
{
    private readonly FableContext _context;
    
    public MessageRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(MessageEntity messageEntity, CancellationToken cancellationToken)
    {
        _context.messages.Add(messageEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(MessageEntity messageEntity, CancellationToken cancellationToken)
    {
        _context.messages.Remove(messageEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<MessageEntity>> GetMessagesByPages(string conversationId, int skip, int pageSize, CancellationToken cancellationToken)
    {
        return await _context.messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedOn)
            .ThenBy(m => m.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<MessageEntity>> GetAllMessagesForConvoAsync(string conversationId, CancellationToken cancellationToken)
    {
        return await _context.messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedOn)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }
}