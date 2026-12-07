using Fable.Application.Models;
using Fable.Application.Models.User;

namespace Fable.Application.Abstractions.Services;

public interface IUserService
{
    Task<Guid> RegisterAsync(RegisterDto register, CancellationToken cancellationToken);
    Task<TokenDto> LoginAsync(LoginDto login, CancellationToken cancellationToken);
    Task<UserDto> GetAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserDto> UpdateAsync(Guid userId, UserUpdateDto user, CancellationToken cancellationToken);
    Task<TokenDto> RefreshTokenAsync(Guid userId, string refreshToken, CancellationToken cancellationToken);
    Task LogOutAsync(string refreshToken, CancellationToken cancellationToken);
}