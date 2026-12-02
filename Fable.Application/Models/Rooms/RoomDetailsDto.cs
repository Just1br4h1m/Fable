namespace Fable.Application.Models.Rooms;

public class RoomDetailsDto
{
    public long Id { get; set; }
    public string Name { get; set; }
    public DateTime CreatedOn { get; set; }
    public List<MemberDto> Members {  get; set; }
}
