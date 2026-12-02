namespace Fable.Application.Models.Rooms;

public abstract record CreateRoomDto(
    Guid UserId,
    string Name,
    string? Password
);