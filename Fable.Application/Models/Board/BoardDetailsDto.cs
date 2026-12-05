using Fable.Domain.Enums;

namespace Fable.Application.Models.Board;

public record BoardDetailsDto(
    long Id,
    Guid UserId,
    string DisplayName,
    DateOnly DateOfBirth,
    Gender Gender,
    UserMood Mood,
    string? UniversityName,
    List<SectionDetailsDto> Sections
);