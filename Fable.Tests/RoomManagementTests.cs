using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.Rooms;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Fable.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Fable.Tests;

public class RoomManagementTests
{
    private readonly RoomManagementService _service;
    
    private readonly Mock<IHashingService> _hashingService = new Mock<IHashingService>();
    private readonly Mock<IMemberRepository> _memberRepoMock = new Mock<IMemberRepository>();
    private readonly Mock<IRoomRepository> _roomRepoMock = new Mock<IRoomRepository>();

    public RoomManagementTests()
    {
        IEncryptionService _encryption = new Mock<IEncryptionService>().Object;
        
        DbContextOptions<FableContext> options = new DbContextOptionsBuilder<FableContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new FableContext(options,  _encryption);

        _service = new RoomManagementService(
            context,
            _hashingService.Object,
            _memberRepoMock.Object,
            _roomRepoMock.Object);
    }

    [Fact]
    public async Task CreateNewRoomAsync_ShouldCreateNewRoom()
    {
        //Arrange
        long roomId = 193232;
        Guid userId = Guid.NewGuid();
        CreateRoomDto room = new CreateRoomDto(userId, "New Room", "Password");

        _hashingService
            .Setup(h => h.ComputeDeterministicHash("Password"))
            .Returns("password-hash");

        _roomRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<RoomEntity>(), CancellationToken.None))
            .Callback<RoomEntity, CancellationToken>((createdRoom, _) => createdRoom.Id = roomId)
            .Returns(Task.CompletedTask);

        _memberRepoMock
            .Setup(m => m.CreateAsync(It.IsAny<MemberEntity>(), CancellationToken.None))
            .Callback<MemberEntity, CancellationToken>((createdMember, _) => createdMember.UserId = userId)
            .Returns(Task.CompletedTask);

        //Act
        long result = await _service.CreateNewRoomAsync(room, CancellationToken.None);

        //Assert
        Assert.Equal(roomId, result);
        _hashingService.Verify(h => h.ComputeDeterministicHash("Password"), Times.Once);
        _roomRepoMock.Verify(
            r => r.CreateAsync(
                It.Is<RoomEntity>(entity =>
                    entity.Name == "New Room" &&
                    entity.PasswordHash == "password-hash"),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task JoinRoomAsync_ShouldThrowException_IfRoomDoesntExist()
    {
        //Arrange
        long roomId = 193232;
        JoinRoomDto room = new JoinRoomDto(roomId, Guid.NewGuid(), "Password");
        
        _roomRepoMock
            .Setup(r => r.GetAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoomEntity?)null);
        
        //Act & Assert
        ArgumentNullException exception = await Assert.ThrowsAsync<ArgumentNullException>(() =>
                _service.JoinRoomAsync(room, CancellationToken.None));
    }
    
    [Fact]
    public async Task JoinRoomAsync_ShouldThrowException_IfPasswordDoesntMatch()
    {
        //Arrange
        long roomId = 193232;
        RoomEntity roomEntity = new RoomEntity() { Id = roomId, PasswordHash = "password-hash" };
        JoinRoomDto room = new JoinRoomDto(roomId, Guid.NewGuid(), "Password");
        
        _roomRepoMock
            .Setup(r => r.GetAsync(room.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roomEntity);
        
        _hashingService
            .Setup(h => h.ComputeDeterministicHash("Password"))
            .Returns("not-password");
        
        //Act && Assert
        Exception exception = await Assert.ThrowsAsync<Exception>(() 
            => _service.JoinRoomAsync(room, CancellationToken.None));
        Assert.Equal("Password Mismatch", exception.Message);
    }
    
    [Fact]
    public async Task JoinRoomAsync_ShouldThrowException_AlreadyJoined()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long roomId = 193232;
        
        List<MemberEntity> members = [new MemberEntity() { UserId = userId }];
        
        RoomEntity roomEntity = new RoomEntity() { Id = roomId, PasswordHash = "password-hash", Members = members };
        JoinRoomDto room = new JoinRoomDto(roomId, userId, "Password");
        
        _roomRepoMock
            .Setup(r => r.GetAsync(room.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roomEntity);
        
        _hashingService
            .Setup(h => h.ComputeDeterministicHash("Password"))
            .Returns("password-hash");
        
        //Act && Assert
        Exception exception = await Assert.ThrowsAsync<Exception>(() =>
            _service.JoinRoomAsync(room, CancellationToken.None));
        Assert.Equal("Already Joined Room", exception.Message);
    }
    
    [Fact]
    public async Task JoinRoomAsync_ShouldJoinRoom()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long roomId = 193232;
        
        List<MemberEntity> members = [new MemberEntity() { UserId = Guid.NewGuid() }];
        
        RoomEntity roomEntity = new RoomEntity() { Id = roomId, PasswordHash = "password-hash", Members = members };
        JoinRoomDto room = new JoinRoomDto(roomId, userId, "Password");
        
        _roomRepoMock
            .Setup(r => r.GetAsync(room.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roomEntity);
        
        _hashingService
            .Setup(h => h.ComputeDeterministicHash("Password"))
            .Returns("password-hash");
        
        _memberRepoMock
            .Setup(m => m.CreateAsync(It.IsAny<MemberEntity>(), CancellationToken.None))
            .Callback<MemberEntity, CancellationToken>((createdMember, _) => createdMember.UserId = userId)
            .Returns(Task.CompletedTask);
        
        //Act
        long result = await _service.JoinRoomAsync(room, CancellationToken.None);
        
        //Assert
        Assert.Equal(roomId, result);
    }

    [Fact]
    public async Task GetRoomAsync_ShouldThrowException_IfRoomDoesntExist()
    {
        //Arrange
        long roomId = 193232;
        
        _roomRepoMock
            .Setup(r => r.GetAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoomEntity?)null);
        
        //Act & Assert
        ArgumentNullException exception = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.GetRoomAsync(roomId, CancellationToken.None));
    }

    [Fact]
    public async Task GetRoomAsync_ShouldGetRoom()
    {
        //Arrange
        long roomId = 193232;
        RoomEntity roomEntity = new RoomEntity() { Id = roomId, PasswordHash = "password-hash" };
        JoinRoomDto room = new JoinRoomDto(roomId, Guid.NewGuid(), "Password");
        
        _roomRepoMock
            .Setup(r => r.GetAsync(room.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roomEntity);
        
        //Act
        RoomDetailsDto? result = await _service.GetRoomAsync(room.Id, CancellationToken.None);
        
        //Assert
        Assert.Equal(roomId, result?.Id);
    }
}