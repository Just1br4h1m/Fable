namespace Fable.Domain.Entities;

public class RoomEntity
{
    public RoomEntity()
    {
    }

    public RoomEntity(long id, string name, DateTime createdOn)
    {
        Id = id;
        Name = name;
        CreatedOn = createdOn;
    }

    public long Id {  get; set; }
    public string Name {  get; set; } = String.Empty;
    public string? PasswordHash {  get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public List<MemberEntity> Members { get; set; } = new List<MemberEntity>();
}