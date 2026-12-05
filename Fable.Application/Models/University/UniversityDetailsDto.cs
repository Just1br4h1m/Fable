namespace Fable.Application.Models.University;

public record UniversityDetailsDto(
    Guid Id,
    string Name,
    string Abbreviation,
    string Country,
    string City,
    string CountryAbbreviation
);