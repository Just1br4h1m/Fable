using Fable.Application.Models.Rooms;

namespace Fable.Application.Abstractions.Services;

public interface IRoomManagementService
{
    Task<long> CreateNewRoomAsync(CreateRoomDto room, CancellationToken cancellationToken);
    Task<long> JoinRoomAsync(JoinRoomDto room, CancellationToken cancellationToken);
    Task<RoomDetailsDto?> GetRoomAsync(long roomId, CancellationToken cancellationToken);
}