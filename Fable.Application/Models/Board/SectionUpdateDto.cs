namespace Fable.Application.Models.Board;

public class SectionUpdateDto
{
    public string Title { get; set; } = String.Empty;
    public bool IsEnabled { get; set; } = true;
    public int Position { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? SettingsJson { get; set; }
    public ICollection<InterestUpdateDto>? Interests { get; set; }
}