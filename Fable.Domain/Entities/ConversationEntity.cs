namespace Fable.Domain.Entities;

public class ConversationEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public long? RoomId { get; set; }
    public List<Guid> Participants { get; set; } = new List<Guid>();
    public bool IsGroup { get; set; }
    public bool IsPublic { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime? UpdatedOn { get; set; }
}