using Fable.Application.Abstractions.Repositories;
using Fable.Application.Models.Conversation;
using Fable.Domain.Entities;
using Fable.Infrastructure.Services;
using Moq;

namespace Fable.Tests;

public class ConversationManagementTests
{
    private readonly ConversationManagementService _service;

    private readonly Mock<IConversationRepository> _conversationRepoMock = new Mock<IConversationRepository>();
    private readonly Mock<IMessageRepository> _messageRepoMock = new Mock<IMessageRepository>();
    private readonly Mock<IRoomRepository> _roomRepoMock = new Mock<IRoomRepository>();
    private readonly Mock<IUserRepository> _userRepoMock = new Mock<IUserRepository>();

    public ConversationManagementTests()
    {
        _service = new ConversationManagementService(
            _conversationRepoMock.Object,
            _messageRepoMock.Object,
            _roomRepoMock.Object,
            _userRepoMock.Object
        );
    }

    [Fact]
    public async Task CreateConversationAsync_ShouldThrowArgumentOutOfRangeException_WhenRoomIdIsZeroOrNegative()
    {
        //Arrange
        ConversationCreateDto dto = new ConversationCreateDto(
            0,
            [Guid.NewGuid()]
        );

        //Act & Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.CreateConversationAsync(dto, CancellationToken.None));
    }

    [Fact]
    public async Task CreateConversationAsync_ShouldThrowArgumentException_WhenRoomDoesNotExist()
    {
        //Arrange
        long roomId = 10;
        ConversationCreateDto dto = new ConversationCreateDto(
            roomId,
            [Guid.NewGuid()]
        );

        _roomRepoMock
            .Setup(repo => repo.GetAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoomEntity?)null);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateConversationAsync(dto, CancellationToken.None));

        Assert.Equal($"Room with id {roomId} not found", exception.Message);
    }

    [Fact]
    public async Task CreateConversationAsync_ShouldCreateGroupConversation_WhenRoomExists()
    {
        //Arrange
        long roomId = 10;
        List<Guid> participants = [Guid.NewGuid(), Guid.NewGuid()];
        ConversationCreateDto dto = new ConversationCreateDto(
            roomId,
            participants
        );

        _roomRepoMock
            .Setup(repo => repo.GetAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoomEntity { Id = roomId });

        ConversationEntity? captured = null;
        _conversationRepoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<ConversationEntity>(), It.IsAny<CancellationToken>()))
            .Callback<ConversationEntity, CancellationToken>((entity, _) => captured = entity)
            .Returns(Task.CompletedTask);

        //Act
        string resultId = await _service.CreateConversationAsync(dto, CancellationToken.None);

        //Assert
        Assert.NotNull(captured);
        Assert.Equal(captured.Id, resultId);
        Assert.Equal(roomId, captured.RoomId);
        Assert.True(captured.IsGroup);
        Assert.False(captured.IsPublic);
        Assert.Equal(participants, captured.Participants);
        _conversationRepoMock.Verify(repo => repo.CreateAsync(captured, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateConversationAsync_ShouldCreateDirectConversation_WhenRoomIdIsNull()
    {
        //Arrange
        List<Guid> participants = [Guid.NewGuid(), Guid.NewGuid()];
        ConversationCreateDto dto = new ConversationCreateDto(
            null,
            participants
        );

        ConversationEntity? captured = null;
        _conversationRepoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<ConversationEntity>(), It.IsAny<CancellationToken>()))
            .Callback<ConversationEntity, CancellationToken>((entity, _) => captured = entity)
            .Returns(Task.CompletedTask);

        //Act
        string resultId = await _service.CreateConversationAsync(dto, CancellationToken.None);

        //Assert
        Assert.NotNull(captured);
        Assert.Equal(captured.Id, resultId);
        Assert.Null(captured.RoomId);
        Assert.False(captured.IsGroup);
        Assert.False(captured.IsPublic);
    }

    [Fact]
    public async Task AddMessageToConversationAsync_ShouldThrowArgumentException_WhenConversationNotFound()
    {
        //Arrange
        string conversationId = "conv-missing";
        MessageCreateDto message = new MessageCreateDto("Hello");

        _conversationRepoMock
            .Setup(repo => repo.GetByIdAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConversationEntity?)null);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.AddMessageToConversationAsync(conversationId, Guid.NewGuid(), message, CancellationToken.None));

        Assert.Equal($"Conversation with id {conversationId} not found", exception.Message);
    }

    [Fact]
    public async Task AddMessageToConversationAsync_ShouldThrowUnauthorizedAccessException_WhenUserNotParticipant()
    {
        //Arrange
        string conversationId = "conv-1";
        Guid senderId = Guid.NewGuid();
        ConversationEntity conversation = new ConversationEntity
        {
            Id = conversationId,
            RoomId = null,
            Participants = [Guid.NewGuid()]
        };
        MessageCreateDto message = new MessageCreateDto ("Hello" );

        _conversationRepoMock
            .Setup(repo => repo.GetByIdAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        //Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.AddMessageToConversationAsync(conversationId, senderId, message, CancellationToken.None));
    }

    [Fact]
    public async Task AddMessageToConversationAsync_ShouldThrowArgumentException_WhenUserNotFound()
    {
        //Arrange
        string conversationId = "conv-1";
        Guid senderId = Guid.NewGuid();
        ConversationEntity conversation = new ConversationEntity
        {
            Id = conversationId,
            RoomId = null,
            Participants = [senderId]
        };
        MessageCreateDto message = new MessageCreateDto ("Hello" );

        _conversationRepoMock
            .Setup(repo => repo.GetByIdAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        _userRepoMock
            .Setup(repo => repo.GetAsync(senderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.AddMessageToConversationAsync(conversationId, senderId, message, CancellationToken.None));

        Assert.Equal($"User with id {senderId} not found", exception.Message);
    }

    [Fact]
    public async Task AddMessageToConversationAsync_ShouldCreateMessageAndReturnConversationId()
    {
        //Arrange
        string conversationId = "conv-1";
        Guid senderId = Guid.NewGuid();
        ConversationEntity conversation = new ConversationEntity
        {
            Id = conversationId,
            RoomId = null,
            Participants = [senderId]
        };
        UserEntity user = new UserEntity { Id = senderId, DisplayName = "Ada" };
        MessageCreateDto message = new MessageCreateDto ("Hello everyone" );

        _conversationRepoMock
            .Setup(repo => repo.GetByIdAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        _userRepoMock
            .Setup(repo => repo.GetAsync(senderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        MessageEntity? captured = null;
        _messageRepoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<MessageEntity>(), It.IsAny<CancellationToken>()))
            .Callback<MessageEntity, CancellationToken>((entity, _) => captured = entity)
            .Returns(Task.CompletedTask);

        //Act
        string result = await _service.AddMessageToConversationAsync(
            conversationId, senderId, message, CancellationToken.None);

        //Assert
        Assert.Equal(conversationId, result);
        Assert.NotNull(captured);
        Assert.Equal(conversationId, captured.ConversationId);
        Assert.Equal(senderId, captured.SenderId);
        Assert.Equal("Ada", captured.SenderName);
        Assert.Equal("Hello everyone", captured.Content);
        _messageRepoMock.Verify(repo => repo.CreateAsync(captured, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddMessage_ShouldThrowArgumentException_WhenConversationForRoomNotFound()
    {
        //Arrange
        long roomId = 55;

        _conversationRepoMock
            .Setup(repo => repo.GetByRoomIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConversationEntity?)null);

        //Act & Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.AddMessage(roomId, Guid.NewGuid(), "Hi", CancellationToken.None));

        Assert.Equal($"Conversation with room id {roomId} not found", exception.Message);
    }

    [Fact]
    public async Task AddMessage_ShouldCreateMessage_WhenUserIsRoomMember()
    {
        //Arrange
        long roomId = 55;
        Guid senderId = Guid.NewGuid();
        ConversationEntity conversation = new ConversationEntity { Id = "conv-55", RoomId = roomId };
        RoomEntity room = new RoomEntity
        {
            Id = roomId,
            Members = [new MemberEntity { UserId = senderId }]
        };
        UserEntity user = new UserEntity { Id = senderId, DisplayName = null };

        _conversationRepoMock
            .Setup(repo => repo.GetByRoomIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        _roomRepoMock
            .Setup(repo => repo.GetAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        _userRepoMock
            .Setup(repo => repo.GetAsync(senderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        MessageEntity? captured = null;
        _messageRepoMock
            .Setup(repo => repo.CreateAsync(It.IsAny<MessageEntity>(), It.IsAny<CancellationToken>()))
            .Callback<MessageEntity, CancellationToken>((entity, _) => captured = entity)
            .Returns(Task.CompletedTask);

        //Act
        await _service.AddMessage(roomId, senderId, "Room message", CancellationToken.None);

        //Assert
        Assert.NotNull(captured);
        Assert.Equal("conv-55", captured.ConversationId);
        Assert.Equal(senderId, captured.SenderId);
        Assert.Equal("No Name", captured.SenderName);
        Assert.Equal("Room message", captured.Content);
        _messageRepoMock.Verify(repo => repo.CreateAsync(captured, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetConversationFromRoomIdAsync_ShouldReturnConversationWithPagedMessages()
    {
        //Arrange
        long roomId = 20;
        Guid requesterId = Guid.NewGuid();
        Guid otherUserId = Guid.NewGuid();
        ConversationRequestDto request = new ConversationRequestDto (2, 5 );
        DateTime timestamp = DateTime.UtcNow;

        ConversationEntity conversation = new ConversationEntity { Id = "conv-20", RoomId = roomId };
        RoomEntity room = new RoomEntity
        {
            Id = roomId,
            Members =
            [
                new MemberEntity { UserId = requesterId },
                new MemberEntity { UserId = otherUserId }
            ]
        };
        List<MessageEntity> messages =
        [
            new MessageEntity { SenderName = "Grace", Content = "Paged message", CreatedOn = timestamp }
        ];

        _conversationRepoMock
            .Setup(repo => repo.GetByRoomIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        _roomRepoMock
            .Setup(repo => repo.GetAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        _messageRepoMock
            .Setup(repo => repo.GetMessagesByPages("conv-20", 5, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(messages);

        //Act
        ConversationDto result = await _service.GetConversationFromRoomIdAsync(
            roomId, requesterId, request, CancellationToken.None);

        //Assert
        Assert.NotNull(result);
        Assert.Equal(roomId, result.RoomId);
        Assert.Equal([requesterId, otherUserId], result.Participants);
        Assert.Single(result.Messages);
        Assert.Equal("Grace", result.Messages[0].SenderName);
        Assert.Equal("Paged message", result.Messages[0].Content);
        Assert.Equal(timestamp, result.Messages[0].CreatedOn);
    }

    [Fact]
    public async Task GetConversationMessagesAsync_ShouldThrowArgumentOutOfRangeException_WhenPageIsInvalid()
    {
        //Arrange
        string conversationId = "conv-1";
        Guid requesterId = Guid.NewGuid();
        ConversationEntity conversation = new ConversationEntity
        {
            Id = conversationId,
            RoomId = null,
            Participants = [requesterId]
        };
        ConversationRequestDto request = new ConversationRequestDto (0, 10 );

        _conversationRepoMock
            .Setup(repo => repo.GetByIdAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        //Act & Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.GetConversationMessagesAsync(conversationId, requesterId, request, CancellationToken.None));
    }

    [Fact]
    public async Task GetConversationMessagesAsync_ShouldReturnMappedMessages()
    {
        //Arrange
        string conversationId = "conv-1";
        Guid requesterId = Guid.NewGuid();
        ConversationEntity conversation = new ConversationEntity
        {
            Id = conversationId,
            RoomId = null,
            Participants = [requesterId]
        };
        ConversationRequestDto request = new ConversationRequestDto (1, 10 );
        DateTime timestamp = DateTime.UtcNow;

        List<MessageEntity> messageEntities =
        [
            new MessageEntity { SenderName = "Ada", Content = "First", CreatedOn = timestamp },
            new MessageEntity { SenderName = "Alan", Content = "Second", CreatedOn = timestamp.AddSeconds(1) }
        ];

        _conversationRepoMock
            .Setup(repo => repo.GetByIdAsync(conversationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        _messageRepoMock
            .Setup(repo => repo.GetMessagesByPages(conversationId, 0, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(messageEntities);

        //Act
        List<MessageDto> result = await _service.GetConversationMessagesAsync(
            conversationId, requesterId, request, CancellationToken.None);

        //Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("Ada", result[0].SenderName);
        Assert.Equal("First", result[0].Content);
        Assert.Equal("Alan", result[1].SenderName);
        Assert.Equal("Second", result[1].Content);
    }
}