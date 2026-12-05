using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IUserInterestRepository
{
    Task CreateAsync(UserInterestEntity userInterest, CancellationToken cancellationToken);
    Task UpdateAsync(UserInterestEntity userInterest, CancellationToken cancellationToken);
    Task DeleteAsync(UserInterestEntity userInterest, CancellationToken cancellationToken);
    Task<UserInterestEntity?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IEnumerable<UserInterestEntity>> GetAllInterestsForBoardAsync(long boardId, CancellationToken cancellationToken);
    Task ReplaceForBoardAsync(long boardId, IReadOnlyCollection<UserInterestEntity> interests, CancellationToken cancellationToken);
}