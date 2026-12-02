namespace Fable.Application.Models.Rooms;

public record JoinRoomDto(
    long Id,
    Guid UserId,
    string Password
);