using Fable.Domain.Enums;

namespace Fable.Application.Models.Rooms;

public record MemberDto(
    string Name,
    RoomRole Role,
    DateTime JoinedOn
);