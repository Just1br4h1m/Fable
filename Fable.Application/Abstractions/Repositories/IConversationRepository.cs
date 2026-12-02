using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IConversationRepository
{
    Task CreateAsync(ConversationEntity conversationEntity, CancellationToken cancellationToken);
    Task DeleteAsync(ConversationEntity conversationEntity, CancellationToken cancellationToken);
    Task<ConversationEntity?> GetByIdAsync(string conversationId, CancellationToken cancellationToken);
    Task<ConversationEntity?> GetByRoomIdAsync(long roomId, CancellationToken cancellationToken);
}