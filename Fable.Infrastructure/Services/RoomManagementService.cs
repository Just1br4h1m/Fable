using AutoMapper;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.Rooms;
using Fable.Domain.Entities;
using Fable.Domain.Enums;
using Fable.Infrastructure.Contexts;

namespace Fable.Infrastructure.Services;

public sealed class RoomManagementService(
    FableContext context,
    IHashingService hashingService,
    IMemberRepository memberRepository,
    IRoomRepository roomRepository)
    : IRoomManagementService
{
    public async Task<long> CreateNewRoomAsync(CreateRoomDto room, CancellationToken cancellationToken)
    {
        string passwordHash = "";
        if (!string.IsNullOrWhiteSpace(room.Password))
            passwordHash = hashingService.ComputeDeterministicHash(room.Password);
        
        RoomEntity roomEntity 
            = new RoomEntity { Name = room.Name, PasswordHash = passwordHash, CreatedOn = DateTime.UtcNow };
        
        await roomRepository.CreateAsync(roomEntity, cancellationToken);
        await AddMember(roomEntity.Id, room.UserId, RoomRole.Admin, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
        
        return roomEntity.Id;
    }

    public async Task<long> JoinRoomAsync(JoinRoomDto room, CancellationToken cancellationToken)
    {
        RoomEntity? roomEntity 
            = await roomRepository.GetAsync(room.Id, cancellationToken);
        
        if (roomEntity == null)
            throw new ArgumentNullException();

        string passwordHash = hashingService.ComputeDeterministicHash(room.Password);
        if (passwordHash != roomEntity.PasswordHash)
            throw new Exception("Password Mismatch");
        
        bool alreadyJoined 
            = roomEntity.Members.Any(member => member.UserId == room.UserId);
        
        if (alreadyJoined)
            throw new Exception("Already Joined Room");
        
        await AddMember(roomEntity.Id, room.UserId, RoomRole.Member, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        
        return roomEntity.Id;
    }

    public async Task<RoomDetailsDto?> GetRoomAsync(long roomId, CancellationToken cancellationToken)
    {
        RoomEntity? roomEntity 
            = await roomRepository.GetAsync(roomId, cancellationToken);

        if (roomEntity == null)
            throw new ArgumentNullException();

        RoomDetailsDto room = new RoomDetailsDto()
        {
            Id = roomEntity.Id,
            Name = roomEntity.Name,
            CreatedOn = roomEntity.CreatedOn,
            Members = roomEntity.Members.Select(member => new MemberDto(
                member.User.DisplayName ?? "No Name Found",
                member.Role,
                member.JoinedOn
            )).ToList()
        };
        
        return room;
    }
    
    private async Task AddMember(long roomId, Guid userId, RoomRole role, CancellationToken cancellationToken)
    {
        MemberEntity memberEntity = new MemberEntity()
            { RoomId = roomId, UserId = userId, Role = role, JoinedOn = DateTime.UtcNow };
        
        await memberRepository.CreateAsync(memberEntity, cancellationToken);
    }
}