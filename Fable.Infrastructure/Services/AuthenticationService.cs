using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Fable.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Fable.Infrastructure.Services;

public class AuthenticationService(
    IConfiguration configuration,
    IRefreshTokenRepository tokenRepository,
    IUserRepository userRepository,
    IHashingService hashingService)
    : IAuthenticationService
{
    private readonly int _authTokenExpiryTime = configuration.GetValue<int>("Auth:AuthTokenExpiryTime(Mins)");
    private readonly int _refreshTokenExpiryTime = configuration.GetValue<int>("Auth:RefreshTokenExpiryTime(Days)");
    
    public async Task<TokenDto> CreateTokenAsync(UserEntity userEntity, CancellationToken cancellationToken)
    {
        UserEntity? user = await userRepository.GetAsync(userEntity.Id, cancellationToken);
        if (user == null)
            throw new UnauthorizedAccessException($"User with id {userEntity.Id} not found");
        
        string accessToken = CreateAuthToken(user, _authTokenExpiryTime);
        string refreshToken = CreateRefreshToken();

        string hashedRefreshToken = hashingService.ComputeDeterministicHash(refreshToken);

        RefreshTokenEntity refreshTokenEntity = new RefreshTokenEntity()
        {
            Token = hashedRefreshToken,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_refreshTokenExpiryTime)
        };
        
        await tokenRepository.CreateAsync(refreshTokenEntity, cancellationToken);
        
        return new TokenDto()
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken
        };
    }

    public async Task<TokenDto> RefreshTokenAsync(Guid userId, string refreshToken, CancellationToken cancellationToken)
    {
        string incomingRefreshTokenHash = hashingService.ComputeDeterministicHash(refreshToken);
        
        RefreshTokenEntity? existingTokenEntity = await tokenRepository.RetrieveByToken(incomingRefreshTokenHash, cancellationToken);
        if (existingTokenEntity == null)
            throw new UnauthorizedAccessException($"Refresh token not found");
        
        if (existingTokenEntity is { IsActive: false, RevokedAt: not null } || existingTokenEntity.ExpiresAt < DateTime.UtcNow)
        {
            await RevokeAllActiveTokensAsync(userId, cancellationToken);
            throw new UnauthorizedAccessException();
        }
        
        UserEntity? user = await userRepository.GetAsync(userId, cancellationToken);
        if (user == null)
            throw new UnauthorizedAccessException($"User with id {userId} not found");
        
        string accessToken = CreateAuthToken(user, _authTokenExpiryTime);
        string newRefreshToken = CreateRefreshToken();
        
        string newRefreshTokenHash = hashingService.ComputeDeterministicHash(newRefreshToken);
        
        existingTokenEntity.RevokedAt = DateTime.UtcNow;
        existingTokenEntity.ReplacedByToken = newRefreshTokenHash;
        
        RefreshTokenEntity newRefreshTokenEntity = new RefreshTokenEntity()
        {
            Token = newRefreshTokenHash,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_refreshTokenExpiryTime)
        };
        
        await tokenRepository.UpdateAsync(existingTokenEntity, cancellationToken);
        await tokenRepository.CreateAsync(newRefreshTokenEntity, cancellationToken);

        return new TokenDto()
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken
        };
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        string refreshTokenHash = hashingService.ComputeDeterministicHash(refreshToken);
        
        RefreshTokenEntity? tokenEntity = await tokenRepository.RetrieveByToken(refreshTokenHash, cancellationToken);
        if (tokenEntity is null || !tokenEntity.IsActive)
            throw new UnauthorizedAccessException("Token not found or already inactive");
        
        tokenEntity.RevokedAt = DateTime.UtcNow;
        await tokenRepository.UpdateAsync(tokenEntity, cancellationToken);
    }

    public async Task<Guid> RetrieveUserId(string refreshToken, CancellationToken cancellationToken)
    {
        string refreshTokenHash = hashingService.ComputeDeterministicHash(refreshToken);
        
        RefreshTokenEntity? existingTokenEntity = await tokenRepository.RetrieveByToken(refreshTokenHash, cancellationToken);
        if (existingTokenEntity == null)
            throw new UnauthorizedAccessException($"Refresh token not found");
        
        return existingTokenEntity.UserId;
    }

    #region helper methods
    
    private string CreateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
    
    private string CreateAuthToken(UserEntity userEntity, int expiresIn)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userEntity.Id.ToString()),
            new Claim(ClaimTypes.Role, userEntity.Role.ToString())
        };
        
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuration.GetValue<string>("AppSettings:Token")!));

        var creds = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: configuration.GetValue<string>("AppSettings:Issuer"),
            audience: configuration.GetValue<string>("AppSettings:Audience"),
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiresIn),
            signingCredentials: creds
        );
        
        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }
    
    private async Task RevokeAllActiveTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        IEnumerable<RefreshTokenEntity> activeTokens =
            await tokenRepository.RetrieveAllTokensForUser(userId, cancellationToken);
        
        DateTime date = DateTime.UtcNow;

        foreach (RefreshTokenEntity token in activeTokens)
            token.RevokedAt = date;
        
        await tokenRepository.UpdateRangeAsync(activeTokens, cancellationToken);
    }
    
    #endregion
}