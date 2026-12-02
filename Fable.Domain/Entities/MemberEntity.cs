using Fable.Domain.Enums;

namespace Fable.Domain.Entities;

public class MemberEntity
{
    public long Id { get; set; }
    public long RoomId { get; set; }
    public Guid UserId { get; set; } = Guid.Empty;
    public RoomRole Role { get; set; }
    public DateTime JoinedOn { get; set; } = DateTime.UtcNow;


    public UserEntity User { get; set; } = null!;
}