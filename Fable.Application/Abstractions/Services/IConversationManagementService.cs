using Fable.Application.Models.Conversation;

namespace Fable.Application.Abstractions.Services;

public interface IConversationManagementService
{
    Task<string> CreateConversationAsync(ConversationCreateDto conversation, CancellationToken cancellationToken);
    Task<string> AddMessageToConversationAsync(string conversationId, Guid senderId, MessageCreateDto message, CancellationToken cancellationToken);
    Task AddMessage(long roomId, Guid senderId, string content, CancellationToken cancellationToken);
    Task<ConversationDto> GetConversationFromRoomIdAsync(long roomId, Guid requesterId, ConversationRequestDto request, CancellationToken cancellationToken);
    Task<List<MessageDto>> GetConversationMessagesAsync(string conversationId, Guid requesterId, ConversationRequestDto request, CancellationToken cancellationToken);
}