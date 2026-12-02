namespace Fable.Application.Models.Conversation;

public class ConversationDto
{
    public string Id { get; set; }
    public long? RoomId  { get; set; }
    public List<Guid> Participants  { get; set; }
    public bool IsGroup { get; set; }
    public bool IsPublic { get; set; }
    public DateTime CreatedOn  { get; set; }
    public DateTime UpdatedOn { get; set; }
    public List<MessageDto> Messages { get; set; }
}
