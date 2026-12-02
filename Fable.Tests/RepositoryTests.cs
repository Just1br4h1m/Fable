using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Fable.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Fable.Tests;

public sealed class RepositoryTests
{
    private readonly MockRepository _mockRepository = new(MockBehavior.Loose);

    [Fact]
    public async Task UserRepository_SupportsCreateLookupUpdateAndDelete()
    {
        await using FableContext context = CreateContext();
        UserRepository repository = new(context);
        UserEntity user = new()
        {
            Id = Guid.NewGuid(),
            Email = "ada@example.com",
            RefreshToken = "refresh-token"
        };

        await repository.CreateAsync(user, CancellationToken.None);

        (await repository.ExistsAsync(user.Id, CancellationToken.None)).Should().BeTrue();
        (await repository.GetAsync(user.Id, CancellationToken.None))?.Id.Should().Be(user.Id);
        (await repository.GetByEmailAsync(user.Email, CancellationToken.None))?.Id.Should().Be(user.Id);
        (await repository.GetByRefreshTokenAsync("refresh-token", CancellationToken.None))?.Id.Should().Be(user.Id);

        user.Email = "ada.updated@example.com";
        await repository.UpdateAsync(user, CancellationToken.None);
        (await repository.GetAsync(user.Id, CancellationToken.None))?.Email.Should().Be(user.Email);

        await repository.DeleteAsync(user, CancellationToken.None);
        (await repository.ExistsAsync(user.Id, CancellationToken.None)).Should().BeFalse();
        (await repository.GetByEmailAsync("ada@example.com", CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task RoomRepository_LoadsMembersAndUsersAndSupportsUpdates()
    {
        await using FableContext context = CreateContext();
        RoomRepository repository = new(context);
        RoomEntity room = new()
        {
            Name = "First room",
            Members =
            [
                new MemberEntity
                {
                    UserId = Guid.NewGuid(),
                    User = new UserEntity { DisplayName = "Ada", Email = "ada@example.com" }
                }
            ]
        };
        await repository.CreateAsync(room, CancellationToken.None);

        RoomEntity? loadedResult = await repository.GetAsync(room.Id, CancellationToken.None);
        RoomEntity loaded = loadedResult.Should().BeOfType<RoomEntity>().Subject;
        loaded.Members.Should().ContainSingle().Which.User.DisplayName.Should().Be("Ada");

        loaded.Name = "Updated room";
        context.ChangeTracker.Clear();
        await repository.UpdateAsync(loaded, CancellationToken.None);
        (await repository.GetAsync(room.Id, CancellationToken.None))?.Name.Should().Be("Updated room");

        await repository.DeleteAsync(loaded, CancellationToken.None);
        (await repository.GetAsync(room.Id, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task MemberRepository_LooksUpMemberWithUserAndChecksRoomMembership()
    {
        await using FableContext context = CreateContext();
        MemberRepository repository = new(context);
        MemberEntity member = new()
        {
            RoomId = 7,
            UserId = Guid.NewGuid(),
            User = new UserEntity { DisplayName = "Grace", Email = "grace@example.com" }
        };
        await repository.CreateAsync(member, CancellationToken.None);

        MemberEntity? loadedResult = await repository.GetByIdAsync(member.Id, CancellationToken.None);
        MemberEntity loaded = loadedResult.Should().BeOfType<MemberEntity>().Subject;
        loaded.User.DisplayName.Should().Be("Grace");
        (await repository.IsMemberAsync(member.Id, member.RoomId, CancellationToken.None)).Should().BeTrue();
        (await repository.IsMemberAsync(member.Id, member.RoomId + 1, CancellationToken.None)).Should().BeFalse();

        await repository.DeleteAsync(member, CancellationToken.None);
        (await repository.GetByIdAsync(member.Id, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task ConversationRepository_FindsByIdAndRoomAndDeletes()
    {
        await using FableContext context = CreateContext();
        ConversationRepository repository = new(context);
        ConversationEntity conversation = new()
        {
            RoomId = 17,
            Participants = [Guid.NewGuid(), Guid.NewGuid()],
            IsGroup = true
        };
        await repository.CreateAsync(conversation, CancellationToken.None);

        (await repository.GetByIdAsync(conversation.Id, CancellationToken.None))?.Id.Should().Be(conversation.Id);
        (await repository.GetByRoomIdAsync(17, CancellationToken.None))?.Id.Should().Be(conversation.Id);
        (await repository.GetByRoomIdAsync(18, CancellationToken.None)).Should().BeNull();

        await repository.DeleteAsync(conversation, CancellationToken.None);
        (await repository.GetByIdAsync(conversation.Id, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task MessageRepository_FiltersOrdersAndPagesMessages()
    {
        await using FableContext context = CreateContext();
        MessageRepository repository = new(context);
        DateTime created = DateTime.UtcNow;
        MessageEntity later = new()
        {
            Id = "b",
            ConversationId = "conversation",
            SenderId = Guid.NewGuid(),
            Content = "later",
            CreatedOn = created.AddMinutes(1)
        };
        MessageEntity earlierSecond = new()
        {
            Id = "c",
            ConversationId = "conversation",
            SenderId = Guid.NewGuid(),
            Content = "second",
            CreatedOn = created
        };
        MessageEntity earlierFirst = new()
        {
            Id = "a",
            ConversationId = "conversation",
            SenderId = Guid.NewGuid(),
            Content = "first",
            CreatedOn = created
        };
        await repository.CreateAsync(later, CancellationToken.None);
        await repository.CreateAsync(earlierSecond, CancellationToken.None);
        await repository.CreateAsync(earlierFirst, CancellationToken.None);
        await repository.CreateAsync(new MessageEntity
        {
            Id = "other",
            ConversationId = "other-conversation",
            SenderId = Guid.NewGuid(),
            Content = "unrelated",
            CreatedOn = created
        }, CancellationToken.None);

        List<MessageEntity> page = await repository.GetMessagesByPages(
            "conversation", 0, 2, CancellationToken.None);
        page.Select(message => message.Id).Should().Equal("a", "c");

        List<MessageEntity> allMessages = await repository.GetAllMessagesForConvoAsync(
            "conversation", CancellationToken.None);
        allMessages.Select(message => message.Id).Should().Equal("a", "c", "b");

        await repository.DeleteAsync(earlierFirst, CancellationToken.None);
        (await repository.GetAllMessagesForConvoAsync("conversation", CancellationToken.None))
            .Select(message => message.Id)
            .Should().NotContain("a");
    }

    private FableContext CreateContext()
    {
        DbContextOptions<FableContext> options = new DbContextOptionsBuilder<FableContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        
        _ = _mockRepository;
        return new FableContext(options);
    }
}