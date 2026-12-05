using Fable.Domain.Enums;

namespace Fable.Application.Models.Board;

public record InterestUpdateDto(
    InterestCategory Category,
    string Text
);
