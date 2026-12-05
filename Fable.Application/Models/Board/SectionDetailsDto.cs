using Fable.Domain.Enums;

namespace Fable.Application.Models.Board;

public class SectionDetailsDto
{
    public Guid Id { get; set; }
    public long BoardId { get; set; }
    public BoardSectionType Type { get; set; }
    public string Title { get; set; } = String.Empty;
    public int Position { get; set; }
    public string Text { get; set; } = string.Empty;
    public ICollection<InterestDetailsDto>? Interests { get; set; }
    public string? SettingsJson { get; set; } 
}