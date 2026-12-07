using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Fable.Domain.Entities;
using Fable.Domain.Enums;
using Fable.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Fable.Tests;

public sealed class AuthenticationServiceTests
{
    private const string SigningKey = "super-secret-signing-key-that-is-at-least-64-bytes-long-for-hmac-sha256!!";
    private const string Issuer = "Fable.Api";
    private const string Audience = "Fable.Client";

    private readonly Mock<IRefreshTokenRepository> _tokenRepoMock = new();
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IHashingService> _hashingServiceMock = new();
    private readonly AuthenticationService _service;

    public AuthenticationServiceTests()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:AuthTokenExpiryTime(Mins)"] = "15",
                ["Auth:RefreshTokenExpiryTime(Days)"] = "7",
                ["AppSettings:Token"] = SigningKey,
                ["AppSettings:Issuer"] = Issuer,
                ["AppSettings:Audience"] = Audience
            })
            .Build();

        _service = new AuthenticationService(
            configuration,
            _tokenRepoMock.Object,
            _userRepoMock.Object,
            _hashingServiceMock.Object);
    }

    [Fact]
    public async Task CreateTokenAsync_WhenUserDoesNotExist_ThrowsUnauthorizedAccessException()
    {
        UserEntity user = new() { Id = Guid.NewGuid(), Role = Role.User };
        _userRepoMock
            .Setup(r => r.GetAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.CreateTokenAsync(user, CancellationToken.None));

        _tokenRepoMock.Verify(
            r => r.CreateAsync(It.IsAny<RefreshTokenEntity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTokenAsync_WhenUserExists_CreatesHashedRefreshTokenAndReturnsJwt()
    {
        UserEntity user = new() { Id = Guid.NewGuid(), Role = Role.User };
        _userRepoMock
            .Setup(r => r.GetAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash(It.IsAny<string>()))
            .Returns((string raw) => $"hashed:{raw}");

        RefreshTokenEntity? savedToken = null;
        _tokenRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<RefreshTokenEntity>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshTokenEntity, CancellationToken>((entity, _) => savedToken = entity)
            .Returns(Task.CompletedTask);

        TokenDto result = await _service.CreateTokenAsync(user, CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.NotNull(savedToken);
        Assert.Equal(user.Id, savedToken.UserId);
        Assert.Equal($"hashed:{result.RefreshToken}", savedToken.Token);
        Assert.True(savedToken.ExpiresAt > DateTime.UtcNow.AddDays(6));

        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Contains(Audience, jwt.Audiences);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == user.Id.ToString());
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == Role.User.ToString());
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenTokenNotFound_ThrowsUnauthorizedAccessException()
    {
        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash("unknown-token"))
            .Returns("hashed-unknown");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-unknown", It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshTokenEntity?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.RefreshTokenAsync(Guid.NewGuid(), "unknown-token", CancellationToken.None));
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenTokenAlreadyRevoked_RevokesAllActiveTokensAndThrows()
    {
        Guid userId = Guid.NewGuid();
        RefreshTokenEntity revokedToken = new()
        {
            Id = 1,
            UserId = userId,
            Token = "hashed-revoked",
            RevokedAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAt = DateTime.UtcNow.AddDays(5)
        };

        RefreshTokenEntity activeToken = new()
        {
            Id = 2,
            UserId = userId,
            Token = "hashed-active",
            RevokedAt = null,
            ExpiresAt = DateTime.UtcNow.AddDays(5)
        };

        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash("revoked-token"))
            .Returns("hashed-revoked");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-revoked", It.IsAny<CancellationToken>()))
            .ReturnsAsync(revokedToken);

        _tokenRepoMock
            .Setup(r => r.RetrieveAllTokensForUser(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([revokedToken, activeToken]);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.RefreshTokenAsync(userId, "revoked-token", CancellationToken.None));

        Assert.NotNull(activeToken.RevokedAt);
        _tokenRepoMock.Verify(
            r => r.UpdateRangeAsync(It.IsAny<IEnumerable<RefreshTokenEntity>>(), CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenTokenExpired_RevokesAllActiveTokensAndThrows()
    {
        Guid userId = Guid.NewGuid();
        RefreshTokenEntity expiredToken = new()
        {
            Id = 1,
            UserId = userId,
            Token = "hashed-expired",
            RevokedAt = null,
            ExpiresAt = DateTime.UtcNow.AddMinutes(-10)
        };

        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash("expired-token"))
            .Returns("hashed-expired");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-expired", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expiredToken);

        _tokenRepoMock
            .Setup(r => r.RetrieveAllTokensForUser(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([expiredToken]);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.RefreshTokenAsync(userId, "expired-token", CancellationToken.None));

        Assert.NotNull(expiredToken.RevokedAt);
        _tokenRepoMock.Verify(
            r => r.UpdateRangeAsync(It.IsAny<IEnumerable<RefreshTokenEntity>>(), CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenValid_RotatesRefreshTokenAndReturnsNewTokens()
    {
        Guid userId = Guid.NewGuid();
        UserEntity user = new() { Id = userId, Role = Role.User };
        RefreshTokenEntity existingToken = new()
        {
            Id = 10,
            UserId = userId,
            Token = "hashed-old",
            RevokedAt = null,
            ExpiresAt = DateTime.UtcNow.AddDays(5)
        };

        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash(It.IsAny<string>()))
            .Returns((string raw) => raw == "old-refresh" ? "hashed-old" : $"hashed:{raw}");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-old", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingToken);

        _userRepoMock
            .Setup(r => r.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        RefreshTokenEntity? createdToken = null;
        _tokenRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<RefreshTokenEntity>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshTokenEntity, CancellationToken>((entity, _) => createdToken = entity)
            .Returns(Task.CompletedTask);

        TokenDto result = await _service.RefreshTokenAsync(userId, "old-refresh", CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.NotEqual("old-refresh", result.RefreshToken);

        Assert.NotNull(existingToken.RevokedAt);
        Assert.Equal($"hashed:{result.RefreshToken}", existingToken.ReplacedByToken);

        Assert.NotNull(createdToken);
        Assert.Equal(userId, createdToken.UserId);
        Assert.Equal($"hashed:{result.RefreshToken}", createdToken.Token);

        _tokenRepoMock.Verify(r => r.UpdateAsync(existingToken, CancellationToken.None), Times.Once);
        _tokenRepoMock.Verify(r => r.CreateAsync(createdToken, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RevokeAsync_WhenTokenMissingOrInactive_ThrowsUnauthorizedAccessException()
    {
        RefreshTokenEntity inactiveToken = new()
        {
            Token = "hashed-inactive",
            RevokedAt = DateTime.UtcNow.AddMinutes(-5),
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };

        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash("inactive-token"))
            .Returns("hashed-inactive");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-inactive", It.IsAny<CancellationToken>()))
            .ReturnsAsync(inactiveToken);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.RevokeAsync("inactive-token", CancellationToken.None));

        _tokenRepoMock.Verify(
            r => r.UpdateAsync(It.IsAny<RefreshTokenEntity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RevokeAsync_WhenTokenActive_SetsRevokedAtAndUpdatesToken()
    {
        RefreshTokenEntity activeToken = new()
        {
            Token = "hashed-active",
            RevokedAt = null,
            ExpiresAt = DateTime.UtcNow.AddDays(3)
        };

        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash("active-token"))
            .Returns("hashed-active");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-active", It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeToken);

        await _service.RevokeAsync("active-token", CancellationToken.None);

        Assert.NotNull(activeToken.RevokedAt);
        _tokenRepoMock.Verify(r => r.UpdateAsync(activeToken, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RetrieveUserId_WhenTokenExists_ReturnsUserId()
    {
        Guid expectedUserId = Guid.NewGuid();
        RefreshTokenEntity token = new() { UserId = expectedUserId, Token = "hashed-token" };

        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash("raw-token"))
            .Returns("hashed-token");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        Guid userId = await _service.RetrieveUserId("raw-token", CancellationToken.None);

        Assert.Equal(expectedUserId, userId);
    }

    [Fact]
    public async Task RetrieveUserId_WhenTokenNotFound_ThrowsUnauthorizedAccessException()
    {
        _hashingServiceMock
            .Setup(h => h.ComputeDeterministicHash("missing-token"))
            .Returns("hashed-missing");

        _tokenRepoMock
            .Setup(r => r.RetrieveByToken("hashed-missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshTokenEntity?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.RetrieveUserId("missing-token", CancellationToken.None));
    }
}