using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IRoomRepository
{
    Task CreateAsync(RoomEntity room, CancellationToken cancellationToken);
    Task<RoomEntity?> GetAsync(long roomId, CancellationToken cancellationToken);
    Task UpdateAsync(RoomEntity room, CancellationToken cancellationToken);
    Task DeleteAsync(RoomEntity room, CancellationToken cancellationToken);
}