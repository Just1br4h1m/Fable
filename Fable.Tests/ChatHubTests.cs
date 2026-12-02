using System.Security.Claims;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Domain.Entities;
using Fable.Infrastructure.Hub;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace Fable.Infrastructure.Tests.Hubs;

public sealed class ChatHubTests
{
    private readonly Mock<IRoomRepository> _roomRepositoryMock = new();
    private readonly Mock<IConversationManagementService> _conversationServiceMock = new();
    private readonly Mock<IHubCallerClients> _clientsMock = new();
    private readonly Mock<IClientProxy> _groupProxyMock = new();
    private readonly Mock<IGroupManager> _groupsMock = new();
    private readonly Mock<HubCallerContext> _hubContextMock = new();

    private readonly Guid _userId = Guid.NewGuid();
    private const string ConnectionId = "conn-123";
    private readonly Dictionary<object, object?> _items = new();

    private ChatHub CreateHub(bool authenticated = true, Guid? userIdOverride = null)
    {
        var effectiveUserId = userIdOverride ?? _userId;
        var claims = authenticated
            ? [new Claim(ClaimTypes.NameIdentifier, effectiveUserId.ToString())]
            : Array.Empty<Claim>();

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticated ? "TestAuth" : null));

        _hubContextMock.SetupGet(c => c.ConnectionId).Returns(ConnectionId);
        _hubContextMock.SetupGet(c => c.User).Returns(principal);
        _hubContextMock.SetupGet(c => c.Items).Returns(_items);
        _hubContextMock.SetupGet(c => c.ConnectionAborted).Returns(CancellationToken.None);

        _clientsMock.Setup(c => c.Group(It.IsAny<string>())).Returns(_groupProxyMock.Object);

        return new ChatHub(_roomRepositoryMock.Object, _conversationServiceMock.Object)
        {
            Context = _hubContextMock.Object,
            Clients = _clientsMock.Object,
            Groups = _groupsMock.Object
        };
    }

    [Fact]
    public async Task JoinSpecificChatRoom_WhenRoomIdIsZeroOrNegative_ThrowsHubException()
    {
        var hub = CreateHub();

        var act = () => hub.JoinSpecificChatRoom(0);

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("Room ID must be greater than zero.");
    }

    [Fact]
    public async Task JoinSpecificChatRoom_WhenUserIdClaimMissing_ThrowsHubException()
    {
        var hub = CreateHub(authenticated: false);

        var act = () => hub.JoinSpecificChatRoom(1);

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("The authenticated user ID is missing or invalid.");
    }

    [Fact]
    public async Task JoinSpecificChatRoom_WhenRoomNotFound_ThrowsHubException()
    {
        _roomRepositoryMock
            .Setup(r => r.GetAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoomEntity?)null);

        var hub = CreateHub();

        var act = () => hub.JoinSpecificChatRoom(42);

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("Room not found.");
    }

    [Fact]
    public async Task JoinSpecificChatRoom_WhenUserIsNotMember_ThrowsHubException()
    {
        var room = CreateRoom(id: 1, memberUserIds: [Guid.NewGuid()]);
        _roomRepositoryMock
            .Setup(r => r.GetAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        var hub = CreateHub();

        var act = () => hub.JoinSpecificChatRoom(1);

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("You are not a member of this room.");
    }

    [Fact]
    public async Task JoinSpecificChatRoom_WhenValid_AddsToGroupSetsItemsAndNotifiesGroup()
    {
        var room = CreateRoom(id: 10, memberUserIds: [_userId], displayName: "Alice");
        _roomRepositoryMock
            .Setup(r => r.GetAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        var hub = CreateHub();

        await hub.JoinSpecificChatRoom(10);

        _groupsMock.Verify(
            g => g.AddToGroupAsync(ConnectionId, "room-10", CancellationToken.None),
            Times.Once);

        _items["ChatHub.RoomId"].Should().Be(10L);
        _items["ChatHub.UserName"].Should().Be("Alice");

        _groupProxyMock.Verify(
            p => p.SendCoreAsync(
                "UserJoined",
                It.Is<object?[]>(args =>
                    args.Length == 2 &&
                    Equals(args[0], "Alice") &&
                    Equals(args[1], "Alice has joined")),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task JoinSpecificChatRoom_WhenAlreadyInSameRoom_IsIdempotent()
    {
        _items["ChatHub.RoomId"] = 10L;
        _items["ChatHub.UserName"] = "Alice";
        var room = CreateRoom(id: 10, memberUserIds: [_userId], displayName: "Alice");
        _roomRepositoryMock
            .Setup(r => r.GetAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        var hub = CreateHub();

        await hub.JoinSpecificChatRoom(10);

        _groupsMock.Verify(
            g => g.AddToGroupAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task JoinSpecificChatRoom_WhenAlreadyInDifferentRoom_ThrowsHubException()
    {
        _items["ChatHub.RoomId"] = 5L;
        var room = CreateRoom(id: 10, memberUserIds: [_userId]);
        _roomRepositoryMock
            .Setup(r => r.GetAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        var hub = CreateHub();

        var act = () => hub.JoinSpecificChatRoom(10);

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("This connection has already joined a different room.");
    }

    [Fact]
    public async Task SendMessage_WhenNotJoinedRoom_ThrowsHubException()
    {
        var hub = CreateHub();

        var act = () => hub.SendMessage("Hello");

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("Join a room before sending messages.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendMessage_WhenContentIsEmptyOrWhitespace_ThrowsHubException(string content)
    {
        _items["ChatHub.RoomId"] = 1L;
        _items["ChatHub.UserName"] = "Alice";
        var hub = CreateHub();

        var act = () => hub.SendMessage(content);

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("Message content cannot be empty.");
    }

    [Fact]
    public async Task SendMessage_WhenContentExceeds4000Chars_ThrowsHubException()
    {
        _items["ChatHub.RoomId"] = 1L;
        _items["ChatHub.UserName"] = "Alice";
        var hub = CreateHub();
        var longMessage = new string('a', 4001);

        var act = () => hub.SendMessage(longMessage);

        await act.Should().ThrowAsync<HubException>()
            .WithMessage("Message content cannot exceed 4000 characters.");
    }

    [Fact]
    public async Task SendMessage_WhenValid_PersistsMessageAndBroadcastsToGroup()
    {
        _items["ChatHub.RoomId"] = 7L;
        _items["ChatHub.UserName"] = "Alice";
        var hub = CreateHub();

        await hub.SendMessage("Hello team!");

        _conversationServiceMock.Verify(
            s => s.AddMessage(7L, _userId, "Hello team!", CancellationToken.None),
            Times.Once);

        _groupProxyMock.Verify(
            p => p.SendCoreAsync(
                "ReceiveMessage",
                It.Is<object?[]>(args =>
                    args.Length == 2 &&
                    Equals(args[0], "Alice") &&
                    Equals(args[1], "Hello team!")),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task OnDisconnectedAsync_WhenJoinedRoom_SendsUserLeftToGroup()
    {
        _items["ChatHub.RoomId"] = 7L;
        _items["ChatHub.UserName"] = "Alice";
        var hub = CreateHub();

        await hub.OnDisconnectedAsync(null);

        _groupProxyMock.Verify(
            p => p.SendCoreAsync(
                "UserLeft",
                It.Is<object?[]>(args => args.Length == 1 && Equals(args[0], "Alice")),
                default),
            Times.Once);
    }

    [Fact]
    public async Task OnDisconnectedAsync_WhenNotJoinedRoom_DoesNotSendUserLeft()
    {
        var hub = CreateHub();

        await hub.OnDisconnectedAsync(null);

        _groupProxyMock.Verify(
            p => p.SendCoreAsync("UserLeft", It.IsAny<object?[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static RoomEntity CreateRoom(
        long id,
        IEnumerable<Guid> memberUserIds,
        string? displayName = "Member")
    {
        // Adjust constructors/properties to match your Fable.Domain.Entities definitions
        var members = memberUserIds.Select(uid => new MemberEntity
        {
            UserId = uid,
            User = new UserEntity { Id = uid, DisplayName = displayName }
        }).ToList();

        return new RoomEntity
        {
            Id = id,
            Members = members
        };
    }
}