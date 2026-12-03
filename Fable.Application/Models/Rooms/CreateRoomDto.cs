namespace Fable.Application.Models.Rooms;

public record CreateRoomDto(
    Guid UserId,
    string Name,
    string? Password
);