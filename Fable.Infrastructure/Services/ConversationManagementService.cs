using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.Conversation;
using Fable.Domain.Entities;

namespace Fable.Infrastructure.Services;

public sealed class ConversationManagementService(
    IConversationRepository conversationRepository,
    IMessageRepository messageRepository,
    IRoomRepository roomRepository,
    IUserRepository userRepository)
    : IConversationManagementService
{
    public async Task<string> CreateConversationAsync(ConversationCreateDto conversation, CancellationToken cancellationToken)
    {
        if (conversation.RoomId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(conversation), "Room ID must be greater than zero.");

        bool isGroup = conversation.RoomId.HasValue;
        if (conversation.RoomId is long roomId &&
            await roomRepository.GetAsync(roomId, cancellationToken) is null)
            throw new ArgumentException($"Room with id {roomId} not found");

        ConversationEntity conversationEntity = new ConversationEntity()
        {
            RoomId = conversation.RoomId,
            Participants = conversation.Participants,
            IsGroup = isGroup,
            IsPublic = false,
            CreatedOn = DateTime.UtcNow
        };
        
        await conversationRepository.CreateAsync(conversationEntity, cancellationToken);
        return conversationEntity.Id;
    }

    public async Task<string> AddMessageToConversationAsync(string conversationId, Guid senderId, MessageCreateDto message,
        CancellationToken cancellationToken)
    {
        ConversationEntity? conversationEntity = await conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversationEntity is null)
            throw new ArgumentException($"Conversation with id {conversationId} not found");

        await EnsureCanAccessAsync(conversationEntity, senderId, cancellationToken);
        
        UserEntity? userEntity = await userRepository.GetAsync(senderId,  cancellationToken);
        if (userEntity is null)
            throw new ArgumentException($"User with id {senderId} not found");

        MessageEntity messageEntity = new MessageEntity()
        {
            ConversationId = conversationId,
            SenderId = userEntity.Id,
            SenderName = userEntity.DisplayName ?? "No Name",
            Content = message.Content,
            CreatedOn = DateTime.UtcNow
        };
        
        await messageRepository.CreateAsync(messageEntity, cancellationToken);
        return conversationEntity.Id;
    }

    public async Task AddMessage(long roomId, Guid senderId, string content, CancellationToken cancellationToken)
    {
        ConversationEntity? conversationEntity = await conversationRepository.GetByRoomIdAsync(roomId, cancellationToken);
        if (conversationEntity is null)
            throw new ArgumentException($"Conversation with room id {roomId} not found");
        
        await EnsureCanAccessAsync(conversationEntity, senderId, cancellationToken);
        
        UserEntity? userEntity = await userRepository.GetAsync(senderId,  cancellationToken);
        if (userEntity is null)
            throw new ArgumentException($"User with id {senderId} not found");

        MessageEntity messageEntity = new MessageEntity()
        {
            ConversationId = conversationEntity.Id,
            Content = content,
            CreatedOn = DateTime.UtcNow,
            SenderId = senderId,
            SenderName = userEntity.DisplayName ?? "No Name"
        };
        
        await messageRepository.CreateAsync(messageEntity, cancellationToken);
    }

    public async Task<ConversationDto> GetConversationFromRoomIdAsync(long roomId, Guid requesterId,
        ConversationRequestDto request, CancellationToken cancellationToken)
    {
        ConversationEntity? conversationEntity = await conversationRepository.GetByRoomIdAsync(roomId, cancellationToken);
        if (conversationEntity is null)
            throw new ArgumentException($"Conversation with id {roomId} not found");

        List<Guid> participants =
            await EnsureCanAccessAsync(conversationEntity, requesterId, cancellationToken);
        int skip = GetSkip(request);
        
        IEnumerable<MessageEntity> messageEntities 
            = await messageRepository.GetMessagesByPages(conversationEntity.Id, skip, request.PageSize, cancellationToken);

        ConversationDto conversation = new ConversationDto
        {
            RoomId = conversationEntity.RoomId,
            Participants = participants,
            Messages = messageEntities.Select(message => new MessageDto()
            {
                SenderName = message.SenderName,
                Content = message.Content,
                CreatedOn = message.CreatedOn
            }).ToList()
        };
        
        return conversation;
    }

    public async Task<List<MessageDto>> GetConversationMessagesAsync(string conversationId, Guid requesterId,
        ConversationRequestDto request, CancellationToken cancellationToken)
    {
        ConversationEntity? conversationEntity =
            await conversationRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversationEntity is null)
            throw new ArgumentException($"Conversation with id {conversationId} not found");

        await EnsureCanAccessAsync(conversationEntity, requesterId, cancellationToken);
        int skip = GetSkip(request);
        IEnumerable<MessageEntity> messageEntities =
            await messageRepository.GetMessagesByPages(conversationId, skip, request.PageSize, cancellationToken);
        
        List<MessageDto> messages = messageEntities.Select(message => new MessageDto()
        {
            SenderName = message.SenderName,
            Content = message.Content,
            CreatedOn = message.CreatedOn
        }).ToList();
        
        return messages;
    }

    private async Task<List<Guid>> EnsureCanAccessAsync(
        ConversationEntity conversation,
        Guid userId,
        CancellationToken cancellationToken)
    {
        List<Guid> participants;
        if (conversation.RoomId is long roomId && roomId > 0)
        {
            RoomEntity? room = await roomRepository.GetAsync(roomId, cancellationToken);
            if (room is null)
                throw new ArgumentException($"Room with id {roomId} not found");

            participants = room.Members.Select(member => member.UserId).ToList();
        }
        else
        {
            participants = conversation.Participants;
        }

        if (!participants.Contains(userId))
            throw new UnauthorizedAccessException("User is not a participant in this conversation.");

        return participants;
    }

    private static int GetSkip(ConversationRequestDto request)
    {
        if (request.Page < 1)
            throw new ArgumentOutOfRangeException(nameof(request), "Page must be greater than zero.");
        if (request.PageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(request), "Page size must be greater than zero.");

        long skip = (long)(request.Page - 1) * request.PageSize;
        if (skip > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(request), "Requested page is too large.");

        return (int)skip;
    }
}