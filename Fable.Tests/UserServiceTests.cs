using AutoMapper;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Fable.Application.Models.User;
using Fable.Domain.Entities;
using Fable.Domain.Enums;
using Fable.Infrastructure.Services;
using Moq;

namespace Fable.Tests;

public class UserServiceTests
{
    private readonly UserService _service;

    private readonly Mock<IAuthenticationService> _authService = new();
    private readonly Mock<IHashingService> _hashingService = new();
    private readonly Mock<IMapper> _mapper = new();
    private readonly Mock<IUserRepository> _userRepoMock = new();

    public UserServiceTests()
    {
        _service = new UserService(
            _authService.Object,
            _hashingService.Object,
            _mapper.Object,
            _userRepoMock.Object
        );
    }

    [Fact]
    public async Task RegisterAsync_ShouldCreateUserAndReturnId()
    {
        // Arrange
        RegisterDto register = new RegisterDto(
            "Ada Lovelace",
            "ada",
            Gender.Female,
            new DateOnly(1815, 12, 10),
            "+1234567890",
            "  Ada@Example.com  ",
            "SecretPassword123!"
        );

        _hashingService
            .Setup(h => h.ComputeDeterministicHash("ada@example.com"))
            .Returns("email-hash");

        _hashingService
            .Setup(h => h.ComputeDeterministicHash(register.UserName))
            .Returns("username-hash");

        _hashingService
            .Setup(h => h.ComputeDeterministicHash(register.Telephone))
            .Returns("tel-hash");

        _hashingService
            .Setup(h => h.HashPassword(It.IsAny<UserEntity>(), register.Password))
            .Returns("hashed-password");

        UserEntity? captured = null;
        _userRepoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()))
            .Callback<UserEntity, CancellationToken>((entity, _) => captured = entity)
            .Returns(Task.CompletedTask);

        // Act
        Guid result = await _service.RegisterAsync(register, CancellationToken.None);

        // Assert
        Assert.NotNull(captured);
        Assert.Equal(captured.Id, result);
        Assert.Equal("Ada Lovelace", captured.DisplayName);
        Assert.Equal("ada", captured.UserName);
        Assert.Equal("username-hash", captured.UserNameHash);
        Assert.Equal(Gender.Female, captured.Gender);
        Assert.Equal("+1234567890", captured.Telephone);
        Assert.Equal(new DateOnly(1815, 12, 10), captured.DateOfBirth);
        Assert.Equal("  Ada@Example.com  ", captured.Email);
        Assert.Equal("email-hash", captured.EmailHash);
        Assert.Equal("tel-hash", captured.TelephoneHash);
        Assert.Equal("hashed-password", captured.PasswordHash);
        Assert.Equal(Role.User, captured.Role);
        Assert.True(captured.IsActive);

        _userRepoMock.Verify(repo => repo.CreateAsync(captured, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowArgumentException_WhenUserNotFound()
    {
        // Arrange
        LoginDto login = new LoginDto("  Missing@Example.com ", "password");

        _userRepoMock
            .Setup(repo => repo.GetByEmailHashAsync("missing@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        // Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.LoginAsync(login, CancellationToken.None));

        Assert.Equal($"User with email {login.Email} not found", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowArgumentException_WhenPasswordIsInvalid()
    {
        // Arrange
        UserEntity userEntity = new UserEntity
        {
            Id = Guid.NewGuid(),
            Email = "ada@example.com",
            PasswordHash = "hash"
        };
        LoginDto login = new LoginDto("ADA@EXAMPLE.COM", "wrong-password");

        _userRepoMock
            .Setup(repo => repo.GetByEmailHashAsync("ada@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _hashingService
            .Setup(h => h.ValidatePassword(userEntity, login.Password, userEntity.PasswordHash))
            .Returns(false);

        // Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.LoginAsync(login, CancellationToken.None));

        Assert.Equal("Email or password is incorrect", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnToken_WhenCredentialsAreValid()
    {
        // Arrange
        UserEntity userEntity = new UserEntity
        {
            Id = Guid.NewGuid(),
            Email = "ada@example.com",
            PasswordHash = "hash"
        };
        LoginDto login = new LoginDto("ada@example.com", "correct-password");
        TokenDto expectedToken = new TokenDto { AccessToken = "access", RefreshToken = "refresh" };

        _userRepoMock
            .Setup(repo => repo.GetByEmailHashAsync("ada@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _hashingService
            .Setup(h => h.ValidatePassword(userEntity, login.Password, userEntity.PasswordHash))
            .Returns(true);

        _authService
            .Setup(a => a.CreateTokenAsync(userEntity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedToken);

        // Act
        TokenDto result = await _service.LoginAsync(login, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("access", result.AccessToken);
        Assert.Equal("refresh", result.RefreshToken);
    }

    [Fact]
    public async Task GetAsync_ShouldThrowArgumentException_WhenUserNotFound()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        // Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetAsync(userId, CancellationToken.None));

        Assert.Equal($"User with id {userId} not found", exception.Message);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnMappedUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity { Id = userId, Email = "ada@example.com" };
        UserDto mappedUser = new UserDto(
            userId,
            "",
            "",
            Gender.Female,
            Role.User,
            new DateOnly(1969, 03, 01),
            userEntity.Email,
            "01234567890"
        );

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _mapper
            .Setup(map => map.Map<UserDto>(userEntity))
            .Returns(mappedUser);

        // Act
        UserDto result = await _service.GetAsync(userId, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.Id);
        Assert.Equal("ada@example.com", result.Email);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenUserNotFound()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        // Act
        bool result = await _service.DeleteAsync(userId, CancellationToken.None);

        // Assert
        Assert.False(result);
        _userRepoMock.Verify(repo => repo.DeleteAsync(
                It.IsAny<UserEntity>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteAndReturnTrue_WhenUserExists()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity { Id = userId };

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        // Act
        bool result = await _service.DeleteAsync(userId, CancellationToken.None);

        // Assert
        Assert.True(result);
        _userRepoMock.Verify(repo => repo.DeleteAsync(
                userEntity,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowArgumentException_WhenUserNotFound()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        UserUpdateDto updateDto = new UserUpdateDto(
            "Ada",
            "",
            Gender.Female,
            new DateOnly(1969, 03, 01),
            "ada@example.com",
            "+1111111111"
        );

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        // Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(userId, updateDto, CancellationToken.None));

        Assert.Equal($"User with id {userId} not found", exception.Message);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowArgumentException_WhenTelephoneIsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity { Id = userId };

        UserUpdateDto updateDto = new UserUpdateDto(
            "Ada",
            "",
            Gender.Female,
            new DateOnly(1969, 03, 01),
            "ada@example.com",
            null
        );

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(userId, updateDto, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateUserAndReturnMappedDto()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity
        {
            Id = userId,
            DisplayName = "Old Name",
            Email = "old@example.com",
            Telephone = "+0000000000"
        };
        UserUpdateDto updateDto = new UserUpdateDto(
            "New Name",
            "",
            Gender.Female,
            new DateOnly(1969, 03, 01),
            "  New@Example.com ",
            "+9999999999"
        );

        UserDto mappedUser = new UserDto(
            userId,
            "New Name",
            "",
            Gender.Female,
            Role.User,
            new DateOnly(1969, 03, 01),
            "  New@Example.com ",
            "+9999999999"
        );

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _hashingService
            .Setup(h => h.ComputeDeterministicHash("+9999999999"))
            .Returns("new-tel-hash");

        _hashingService
            .Setup(h => h.ComputeDeterministicHash("new@example.com"))
            .Returns("new-email-hash");

        _mapper
            .Setup(map => map.Map(updateDto, userEntity))
            .Callback<UserUpdateDto, UserEntity>((src, dest) =>
            {
                dest.DisplayName = src.DisplayName;
                dest.Email = src.Email;
                dest.Telephone = src.Telephone;
            })
            .Returns(userEntity);

        _mapper
            .Setup(map => map.Map<UserDto>(userEntity))
            .Returns(mappedUser);

        // Act
        UserDto result = await _service.UpdateAsync(userId, updateDto, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("New Name", result.DisplayName);
        Assert.Equal("new-tel-hash", userEntity.TelephoneHash);
        Assert.Equal("new-email-hash", userEntity.EmailHash);
        _userRepoMock.Verify(repo => repo.UpdateAsync(
                userEntity,
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_ShouldReturnToken()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        TokenDto expectedToken = new TokenDto { AccessToken = "new-access", RefreshToken = "new-refresh" };

        _authService
            .Setup(a => a.RefreshTokenAsync(userId, "refresh-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedToken);

        // Act
        TokenDto result = await _service.RefreshTokenAsync(userId, "refresh-token", CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("new-access", result.AccessToken);
        Assert.Equal("new-refresh", result.RefreshToken);
    }

    [Fact]
    public async Task LogOutAsync_ShouldRevokeRefreshToken()
    {
        // Arrange
        const string refreshToken = "refresh-token";

        _authService
            .Setup(a => a.RevokeAsync(refreshToken, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _service.LogOutAsync(refreshToken, CancellationToken.None);

        // Assert
        _authService.Verify(a => a.RevokeAsync(refreshToken, CancellationToken.None), Times.Once);
    }
}