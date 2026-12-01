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

public class AuthenticationService: IAuthenticationService
{
    private const int AUTH_TOKEN_EXPIRY_TIME = 15;
    private const int REFRESH_TOKEN_EXPIRY_TIME = 7;
    
    private readonly IConfiguration _configuration;
    private readonly IUserRepository _userRepository;

    public AuthenticationService(
        IConfiguration configuration, 
        IUserRepository userRepository)
    {
        _configuration = configuration;
        _userRepository = userRepository;
    }
    
    public async Task<TokenDto> CreateTokenAsync(UserEntity? userEntity, CancellationToken cancellationToken)
    {
        return new TokenDto()
        {
            AccessToken = CreateAuthToken(userEntity),
            RefreshToken = await GenerateAndSaveRefreshToken(userEntity, cancellationToken),
        };
    }

    public async Task<TokenDto> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        UserEntity? userEntity =
            await _userRepository.GetByRefreshTokenAsync(refreshToken, cancellationToken);
        
        if (userEntity == null)
            throw new ArgumentNullException(nameof(userEntity));
        
        bool isTokenValid =
            await ValidateRefreshTokenAsync(userEntity.Id, refreshToken, cancellationToken);

        if (!isTokenValid)
        {
            string newAccessToken = CreateAuthToken(userEntity);
            string newRefreshToken = await GenerateAndSaveRefreshToken(userEntity, cancellationToken);

            return new TokenDto
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
            };
        }
        
        return new TokenDto
        {
            AccessToken = CreateAuthToken(userEntity),
            RefreshToken = userEntity.RefreshToken ?? string.Empty
        };
    }
    
    private string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    private async Task<string> GenerateAndSaveRefreshToken(UserEntity userEntity, CancellationToken cancellationToken)
    {
        string refreshToken = GenerateRefreshToken();
        userEntity.RefreshToken = refreshToken;
        userEntity.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(REFRESH_TOKEN_EXPIRY_TIME);
        await _userRepository.UpdateAsync(userEntity, cancellationToken);
        return refreshToken;
    }

    private string CreateAuthToken(UserEntity userEntity)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userEntity.Id.ToString()),
            new Claim(ClaimTypes.Role, userEntity.Role.ToString()),
            new Claim(ClaimTypes.Email, userEntity.Email)
        };
        
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration.GetValue<string>("AppSettings:Token")!));

        var creds = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: _configuration.GetValue<string>("AppSettings:Issuer"),
            audience: _configuration.GetValue<string>("AppSettings:Audience"),
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(AUTH_TOKEN_EXPIRY_TIME),
            signingCredentials: creds
        );
        
        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }

    private async Task<bool> ValidateRefreshTokenAsync(
        Guid userId,
        string refreshToken,
        CancellationToken cancellationToken)
    {
        UserEntity? userEntity = 
            await _userRepository.GetAsync(userId, cancellationToken);
        
        if (userEntity == null)
            throw new ArgumentNullException(nameof(userEntity));
        
        if (userEntity.RefreshToken != refreshToken || 
            userEntity.RefreshTokenExpiresAt <= DateTime.UtcNow)
        {
            return false;
        }
        
        return true;
    }
}