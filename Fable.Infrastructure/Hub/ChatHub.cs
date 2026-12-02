using System.Security.Claims;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Fable.Infrastructure.Hub;

[Authorize]
public sealed class ChatHub(
    IRoomRepository roomRepository,
    IConversationManagementService conversationManagementService)
    : Microsoft.AspNetCore.SignalR.Hub
{
    private const string RoomIdItemKey = "ChatHub.RoomId";
    private const string UserNameItemKey = "ChatHub.UserName";

    public async Task JoinSpecificChatRoom(long roomId)
    {
        if (roomId <= 0)
            throw new HubException("Room ID must be greater than zero.");

        Guid userId = GetUserId();
        RoomEntity? room = await roomRepository.GetAsync(roomId, Context.ConnectionAborted);
        if (room is null)
            throw new HubException("Room not found.");

        MemberEntity? member = room.Members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
            throw new HubException("You are not a member of this room.");

        if (Context.Items.TryGetValue(RoomIdItemKey, out object? currentRoomId))
        {
            if (currentRoomId is long joinedRoomId && joinedRoomId == roomId)
                return;

            throw new HubException("This connection has already joined a different room.");
        }

        string userName = member.User.DisplayName ?? "No Name";
        string groupName = GetGroupName(roomId);

        await Groups.AddToGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
        Context.Items[RoomIdItemKey] = roomId;
        Context.Items[UserNameItemKey] = userName;

        await Clients.Group(groupName).SendAsync(
            "UserJoined",
            userName,
            $"{userName} has joined",
            Context.ConnectionAborted);
    }

    public async Task SendMessage(string content)
    {
        if (!Context.Items.TryGetValue(RoomIdItemKey, out object? roomIdValue) ||
            roomIdValue is not long roomId ||
            !Context.Items.TryGetValue(UserNameItemKey, out object? userNameValue) ||
            userNameValue is not string userName)
        {
            throw new HubException("Join a room before sending messages.");
        }

        if (string.IsNullOrWhiteSpace(content))
            throw new HubException("Message content cannot be empty.");
        if (content.Length > 4000)
            throw new HubException("Message content cannot exceed 4000 characters.");

        await conversationManagementService.AddMessage(
            roomId,
            GetUserId(),
            content,
            Context.ConnectionAborted);

        await Clients.Group(GetGroupName(roomId)).SendAsync(
            "ReceiveMessage",
            userName,
            content,
            Context.ConnectionAborted);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(RoomIdItemKey, out object? roomIdValue) &&
            roomIdValue is long roomId &&
            Context.Items.TryGetValue(UserNameItemKey, out object? userNameValue) &&
            userNameValue is string userName)
        {
            await Clients.Group(GetGroupName(roomId)).SendAsync("UserLeft", userName);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private Guid GetUserId()
    {
        string? userIdValue = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdValue, out Guid userId))
            throw new HubException("The authenticated user ID is missing or invalid.");

        return userId;
    }

    private static string GetGroupName(long roomId) => $"room-{roomId}";
}
