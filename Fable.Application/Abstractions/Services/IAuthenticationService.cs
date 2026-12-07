using Fable.Application.Models;
using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Services;

public interface IAuthenticationService
{
    Task<Guid> RetrieveUserId(string refreshToken, CancellationToken cancellationToken);
    Task<TokenDto> CreateTokenAsync(UserEntity userEntity, CancellationToken cancellationToken);
    Task<TokenDto> RefreshTokenAsync(Guid userId, string refreshToken, CancellationToken cancellationToken);
    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken);
}