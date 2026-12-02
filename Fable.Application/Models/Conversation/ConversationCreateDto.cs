namespace Fable.Application.Models.Conversation;

public record ConversationCreateDto(
    long? RoomId,
    List<Guid> Participants
);