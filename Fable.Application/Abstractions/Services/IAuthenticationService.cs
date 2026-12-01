using Fable.Application.Models;
using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Services;

public interface IAuthenticationService
{
    Task<TokenDto> CreateTokenAsync(UserEntity? userEntity, CancellationToken cancellationToken);
    Task<TokenDto> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
}