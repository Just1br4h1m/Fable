using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IUserBoardRepository
{
    Task CreateAsync(UserBoardEntity  userBoardEntity, CancellationToken cancellationToken);
    Task UpdateAsync(UserBoardEntity  userBoardEntity, CancellationToken cancellationToken);
    Task<UserBoardEntity?> RetrieveAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserBoardEntity?> RetrieveByBoardIdAsync(long boardId, CancellationToken cancellationToken);
}