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

    private readonly Mock<IAuthenticationService> _authService = new Mock<IAuthenticationService>();
    private readonly Mock<IHashingService> _hashingService = new Mock<IHashingService>();
    private readonly Mock<IMapper> _mapper = new Mock<IMapper>();
    private readonly Mock<IUserRepository> _userRepoMock = new Mock<IUserRepository>();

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
        //Arrange
        RegisterDto register = new RegisterDto
        (
            "Ada Lovelace",
            "ada",
            Gender.Female,
            new DateOnly(1815, 12, 10),
            "+1234567890",
            "ada@example.com",
            "SecretPassword123!"
        );

        PasswordDto password = new PasswordDto
        (
            "salt-value",
            "hashed-password"
        );

        _hashingService
            .Setup(h => h.CreateHashAndSalt(register.Password))
            .Returns(password);

        _hashingService
            .Setup(h => h.ComputeDeterministicHash(register.Email))
            .Returns("email-hash");

        _hashingService
            .Setup(h => h.ComputeDeterministicHash(register.Telephone))
            .Returns("tel-hash");

        UserEntity? captured = null;
        _userRepoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()))
            .Callback<UserEntity, CancellationToken>((entity, _) => captured = entity)
            .Returns(Task.CompletedTask);

        //Act
        Guid result = await _service.RegisterAsync(register, CancellationToken.None);

        //Assert
        Assert.NotNull(captured);
        Assert.Equal(captured.Id, result);
        Assert.Equal("Ada Lovelace", captured.DisplayName);
        Assert.Equal("ada", captured.UserName);
        Assert.Equal(Gender.Female, captured.Gender);
        Assert.Equal("+1234567890", captured.Telephone);
        Assert.Equal(new DateOnly(1815, 12, 10), captured.DateOfBirth);
        Assert.Equal("ada@example.com", captured.Email);
        Assert.Equal("email-hash", captured.EmailHash);
        Assert.Equal("tel-hash", captured.TelephoneHash);
        Assert.Equal("hashed-password", captured.PasswordHash);
        Assert.Equal("salt-value", captured.PasswordSalt);
        Assert.Equal(Role.User, captured.Role);
        Assert.True(captured.IsActive);
        _userRepoMock.Verify(repo => repo.CreateAsync(captured, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowArgumentException_WhenUserNotFound()
    {
        //Arrange
        LoginDto login = new LoginDto("missing@example.com", "password");

        _userRepoMock
            .Setup(repo => repo.GetByEmailAsync(login.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.LoginAsync(login, CancellationToken.None));

        Assert.Equal($"User with email {login.Email} not found", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowArgumentException_WhenPasswordIsInvalid()
    {
        //Arrange
        UserEntity userEntity = new UserEntity
        {
            Id = Guid.NewGuid(),
            Email = "ada@example.com",
            PasswordHash = "hash",
            PasswordSalt = "salt"
        };
        LoginDto login = new LoginDto(userEntity.Email, "wrong-password");

        _userRepoMock
            .Setup(repo => repo.GetByEmailAsync(login.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _hashingService
            .Setup(h => h.ValidatePassword(login.Password, userEntity.PasswordHash, userEntity.PasswordSalt))
            .Returns(false);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.LoginAsync(login, CancellationToken.None));

        Assert.Equal("Email or password is incorrect", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_ShouldReturnToken_WhenCredentialsAreValid()
    {
        //Arrange
        UserEntity userEntity = new UserEntity
        {
            Id = Guid.NewGuid(),
            Email = "ada@example.com",
            PasswordHash = "hash",
            PasswordSalt = "salt"
        };
        LoginDto login = new LoginDto(userEntity.Email, "correct-password");
        TokenDto expectedToken = new TokenDto { AccessToken = "access", RefreshToken = "refresh" };

        _userRepoMock
            .Setup(repo => repo.GetByEmailAsync(login.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _hashingService
            .Setup(h => h.ValidatePassword(login.Password, userEntity.PasswordHash, userEntity.PasswordSalt))
            .Returns(true);

        _authService
            .Setup(a => a.CreateTokenAsync(userEntity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedToken);

        //Act
        TokenDto result = await _service.LoginAsync(login, CancellationToken.None);

        //Assert
        Assert.NotNull(result);
        Assert.Equal("access", result.AccessToken);
        Assert.Equal("refresh", result.RefreshToken);
    }

    [Fact]
    public async Task GetAsync_ShouldThrowArgumentException_WhenUserNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetAsync(userId, CancellationToken.None));

        Assert.Equal($"User with id {userId} not found", exception.Message);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnMappedUser()
    {
        //Arrange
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

        //Act
        UserDto result = await _service.GetAsync(userId, CancellationToken.None);

        //Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.Id);
        Assert.Equal("ada@example.com", result.Email);
    }

    [Fact]
    public async Task DeleteAsync_ShouldReturnFalse_WhenUserNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        //Act
        bool result = await _service.DeleteAsync(userId, CancellationToken.None);

        //Assert
        Assert.False(result);
        _userRepoMock.Verify(repo => repo.DeleteAsync(
            It.IsAny<UserEntity>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ShouldDeleteAndReturnTrue_WhenUserExists()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity { Id = userId };

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        //Act
        bool result = await _service.DeleteAsync(userId, CancellationToken.None);

        //Assert
        Assert.True(result);
        _userRepoMock.Verify(repo => repo.DeleteAsync(
            userEntity,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowArgumentException_WhenUserNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserUpdateDto updateDto = new UserUpdateDto(
            "Ada",
            "",
            Gender.Female,
            Role.User,
            new DateOnly(1969, 03, 01),
            "",
            "+1111111111"
        );
        
        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(userId, updateDto, CancellationToken.None));

        Assert.Equal($"User with id {userId} not found", exception.Message);
    }

    [Fact]
    public async Task UpdateAsync_ShouldThrowArgumentException_WhenTelephoneIsNull()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity { Id = userId };

        UserUpdateDto updateDto = new UserUpdateDto(
            "Ada",
            "",
            Gender.Female,
            Role.User,
            new DateOnly(1969, 03, 01),
            "",
            null
        );
        
        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        //Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(userId, updateDto, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateUserAndReturnMappedDto()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity { Id = userId, DisplayName = "Old Name", Telephone = "+0000000000" };
        UserUpdateDto updateDto = new UserUpdateDto(
            "New Name",
            "",
            Gender.Female,
            Role.User,
            new DateOnly(1969, 03, 01),
            userEntity.Email,
            "+9999999999"
        );
        
        UserDto mappedUser = new UserDto(
            userId,
            "New Name",
            "",
            Gender.Female,
            Role.User,
            new DateOnly(1969, 03, 01),
            userEntity.Email,
            "+9999999999"
        );

        _userRepoMock
            .Setup(repo => repo.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _hashingService
            .Setup(h => h.ComputeDeterministicHash("+9999999999"))
            .Returns("new-tel-hash");

        _mapper
            .Setup(map => map.Map(updateDto, userEntity))
            .Callback<UserUpdateDto, UserEntity>((src, dest) =>
            {
                dest.DisplayName = src.DisplayName;
                dest.Telephone = src.Telephone;
            })
            .Returns(userEntity);

        _mapper
            .Setup(map => map.Map<UserDto>(userEntity))
            .Returns(mappedUser);

        //Act
        UserDto result = await _service.UpdateAsync(userId, updateDto, CancellationToken.None);

        //Assert
        Assert.NotNull(result);
        Assert.Equal("New Name", result.DisplayName);
        Assert.Equal("new-tel-hash", userEntity.TelephoneHash);
        _userRepoMock.Verify(repo => repo.UpdateAsync(
            userEntity,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RefreshTokenAsync_ShouldReturnToken()
    {
        //Arrange
        TokenDto expectedToken = new TokenDto { AccessToken = "new-access", RefreshToken = "new-refresh" };

        _authService
            .Setup(a => a.RefreshTokenAsync("refresh-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedToken);

        //Act
        TokenDto result = await _service.RefreshTokenAsync("refresh-token", CancellationToken.None);

        //Assert
        Assert.NotNull(result);
        Assert.Equal("new-access", result.AccessToken);
        Assert.Equal("new-refresh", result.RefreshToken);
    }
}