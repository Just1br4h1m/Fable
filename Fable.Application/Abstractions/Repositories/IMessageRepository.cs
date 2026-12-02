using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IMessageRepository
{
    Task CreateAsync(MessageEntity messageEntity, CancellationToken cancellationToken);
    Task DeleteAsync(MessageEntity messageEntity, CancellationToken cancellationToken);
    Task<List<MessageEntity>> GetMessagesByPages(string conversationId, int skip, int pageSize, CancellationToken cancellationToken);
    Task<List<MessageEntity>> GetAllMessagesForConvoAsync(string conversationId, CancellationToken cancellationToken);
}