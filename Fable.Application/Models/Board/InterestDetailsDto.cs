using Fable.Domain.Enums;

namespace Fable.Application.Models.Board;

public record InterestDetailsDto(
    int Id,
    InterestCategory Category,
    string Text
);