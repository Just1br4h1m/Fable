namespace Fable.Domain.Entities;

public class UniversityEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Abbreviation { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string CountryAbbreviation { get; set; } = string.Empty;
    
    public IEnumerable<UserBoardEntity> Boards { get; set; } = new List<UserBoardEntity>();
}