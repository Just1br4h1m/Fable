namespace Fable.Application.Models.Conversation;

public record MessageDto
{
    public string Id { get; set; }
    public string ConversationId { get; set; }
    public string SenderId { get; set; }
    public string SenderName { get; set; }
    public string Content { get; set; }
    public DateTime CreatedOn { get; set; }
}
