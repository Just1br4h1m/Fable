using Fable.Domain.Enums;

namespace Fable.Domain.Entities;

public class BoardSectionEntity
{
    public Guid Id { get; set; }
    public long BoardId { get; set; }
    
    public BoardSectionType Type { get; set; }
    public string Title { get; set; } = String.Empty;
    public int Position { get; set; }
    
    public bool IsEnabled { get; set; } = true;
    
    public string? SettingsJson { get; set; }

    public UserBoardEntity Board { get; set; } = null!;
}