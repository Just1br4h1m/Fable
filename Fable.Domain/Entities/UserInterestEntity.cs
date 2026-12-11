using Fable.Domain.Enums;

namespace Fable.Domain.Entities;

public class UserInterestEntity
{
    public int Id {  get; set; }
    public long BoardId { get; set; }
    
    public InterestCategory Category { get; set; } = InterestCategory.General;
    public string? Text { get; set; }
    
    public UserBoardEntity? Board { get; set; }
}