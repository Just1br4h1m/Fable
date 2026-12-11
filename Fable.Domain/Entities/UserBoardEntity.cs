using Fable.Domain.Enums;

namespace Fable.Domain.Entities;

public class UserBoardEntity
{
    public long Id {  get; set; }
    public Guid UserId { get; set; }
    public string? AboutMe { get; set; }
    public UserMood Mood { get; set; } = UserMood.Other;
    
    public Guid? UniversityId { get; set; }
    public UniversityEntity? University { get; set; } 
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    
    public UserEntity User { get; set; } = null!;
    
    public ICollection<UserInterestEntity> Interests { get; set; } = new List<UserInterestEntity>();
    public ICollection<BoardSectionEntity> Sections { get; set; } = new List<BoardSectionEntity>();
}