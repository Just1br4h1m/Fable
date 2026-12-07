using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IUserRepository
{
    Task CreateAsync(UserEntity userEntity, CancellationToken cancellationToken);
    Task DeleteAsync(UserEntity userEntity, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserEntity?> GetAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserEntity?> GetByEmailHashAsync(string email, CancellationToken cancellationToken);
    Task<UserEntity?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
    Task UpdateAsync(UserEntity userEntity, CancellationToken cancellationToken);
}