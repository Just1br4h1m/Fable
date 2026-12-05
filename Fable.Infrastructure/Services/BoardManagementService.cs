using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.Board;
using Fable.Domain.Entities;
using Fable.Domain.Enums;

namespace Fable.Infrastructure.Services;

public sealed class BoardManagementService(
    IBoardSectionRepository sectionRepository,
    IUserRepository userRepository,
    IUserBoardRepository userBoardRepository,
    IUserInterestRepository interestRepository
): IBoardManagementService
{
    
    public async Task<BoardDetailsDto> CreateNewBoardAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserEntity? userEntity = await userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");

        if (await userBoardRepository.RetrieveAsync(userId, cancellationToken) is not null)
            throw new InvalidOperationException($"User with id {userId} already has a board");

        UserBoardEntity boardEntity =
            new UserBoardEntity() { UserId = userId, AboutMe = "", Mood = UserMood.Happy, CreatedAt = DateTime.UtcNow };
        
        await userBoardRepository.CreateAsync(boardEntity, cancellationToken);
        
        return await MapBoard(boardEntity, userEntity, cancellationToken);
    }

    public async Task<BoardDetailsDto> AddSectionAsync(Guid userId, BoardSectionType sectionType, CancellationToken cancellationToken)
    {
        UserBoardEntity? boardEntity = await userBoardRepository.RetrieveAsync(userId, cancellationToken);
        if (boardEntity == null)
            throw new ArgumentException($"Board with user id {userId} not found");
        
        UserEntity? userEntity = await userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");
        
        bool doesTypeExist = Enum.IsDefined(typeof(BoardSectionType), sectionType);
        if (!doesTypeExist)
            throw new ArgumentException("Enum type doesn't exist");
        
        bool sectionExists = await SectionExistsAsync(boardEntity.Id, sectionType, cancellationToken);
        if (sectionExists)
            throw new ArgumentException($"Board with id {boardEntity.Id} and this type {sectionType} already exists");
        
        IEnumerable<BoardSectionEntity> sectionEntities
            = await sectionRepository.GetForBoardAsync(boardEntity.Id, cancellationToken);
        
        BoardSectionEntity sectionEntity 
            = new BoardSectionEntity() { BoardId =  boardEntity.Id, Type = sectionType };
        
        List<BoardSectionEntity> sections 
            = sectionEntities.ToList();
        
        if (!sections.Any())
            sectionEntity.Position = 0;
        else
            sectionEntity.Position = sections.Max(s => s.Position) + 1;
        
        await sectionRepository.CreateAsync(sectionEntity, cancellationToken);
        
        //Returning back the board details
        return await MapBoard(boardEntity, boardEntity.User, cancellationToken);
    }
    
    public async Task<BoardDetailsDto> UpdateSectionAsync(Guid userId, Guid sectionId, SectionUpdateDto section, CancellationToken cancellationToken)
    {
        BoardSectionEntity? sectionEntity 
            = await sectionRepository.RetrieveAsync(sectionId, cancellationToken);
        if (sectionEntity == null)
            throw new ArgumentException($"Section with id {sectionId} not found");
        
        UserEntity? userEntity = await userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");
        
        UserBoardEntity? boardEntity
            = await userBoardRepository.RetrieveAsync(userId, cancellationToken);
        if (boardEntity == null)
            throw new ArgumentException($"Board with user id {userId} not found");
        if (sectionEntity.BoardId != boardEntity.Id)
            throw new UnauthorizedAccessException("The section does not belong to this user's board");
        if (section.Position < 0)
            throw new ArgumentException("Section position cannot be negative");

        List<UserInterestEntity>? updatedInterests = null;
        if (sectionEntity.Type == BoardSectionType.Interests && section.Interests is not null)
        {
            updatedInterests = section.Interests.Select(interest =>
            {
                if (!Enum.IsDefined(interest.Category))
                    throw new ArgumentException($"Unknown interest category: {interest.Category}");

                return new UserInterestEntity
                {
                    UserBoardId = boardEntity.Id,
                    Category = interest.Category,
                    Text = interest.Text
                };
            }).ToList();
        }

        sectionEntity.Title = section.Title.Trim();
        sectionEntity.Position = section.Position;
        sectionEntity.IsEnabled = section.IsEnabled;
        sectionEntity.SettingsJson = section.SettingsJson;

        if (sectionEntity.Type == BoardSectionType.About)
            boardEntity.AboutMe = section.Text;

        boardEntity.UpdatedAt = DateTime.UtcNow;

        if (updatedInterests is not null)
            await interestRepository.ReplaceForBoardAsync(boardEntity.Id, updatedInterests, cancellationToken);
        else
            await sectionRepository.UpdateAsync(sectionEntity, cancellationToken);
        
        //Returning back the board details
        return await MapBoard(boardEntity, boardEntity.User, cancellationToken);
    }

    public async Task<BoardDetailsDto> ToggleSectionAsync(Guid userId, Guid sectionId, bool toggle, CancellationToken cancellationToken)
    {
        BoardSectionEntity? sectionEntity 
            = await sectionRepository.RetrieveAsync(sectionId, cancellationToken);
        if (sectionEntity == null)
            throw new ArgumentException($"Section with id {sectionId} not found");
        
        UserEntity? userEntity = await userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");
        
        UserBoardEntity? boardEntity
            = await userBoardRepository.RetrieveAsync(userId, cancellationToken);
        if (boardEntity == null)
            throw new ArgumentException($"Board with user id {userId} not found");
        if (sectionEntity.BoardId != boardEntity.Id)
            throw new UnauthorizedAccessException("The section does not belong to this user's board");

        sectionEntity.IsEnabled = toggle;
        await sectionRepository.UpdateAsync(sectionEntity, cancellationToken);
        
        return await MapBoard(boardEntity, boardEntity.User, cancellationToken);
    }

    public async Task<List<SectionDetailsDto>> GetDisabledSectionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserBoardEntity? boardEntity
            = await userBoardRepository.RetrieveAsync(userId, cancellationToken);
        if (boardEntity == null)
            throw new ArgumentException($"Board with user id {userId} not found");
        
        UserEntity? userEntity = await userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");
        
        IEnumerable<BoardSectionEntity> sectionEntities = await sectionRepository.GetForBoardAsync(boardEntity.Id, cancellationToken);
        
        List<SectionDetailsDto> sections = sectionEntities
            .Where(s => s.IsEnabled == false)
            .Select(section => new SectionDetailsDto()
            {
                Id = section.Id,
                BoardId = section.BoardId,
                Title = section.Title,
                Position = section.Position,
                Type = section.Type,
            }).ToList();
        
        return sections;
    }

    public async Task<BoardDetailsDto> GetBoardAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserBoardEntity? boardEntity = await userBoardRepository.RetrieveAsync(userId, cancellationToken);
        if (boardEntity == null)
            throw new ArgumentException($"Board with user id {userId} not found");
        
        UserEntity? userEntity = await userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");
        
        return await MapBoard(boardEntity, boardEntity.User, cancellationToken);
    }

    public async Task<BoardDetailsDto> UpdateBoardAsync(Guid userId, BoardUpdateDto board, CancellationToken cancellationToken)
    {
        UserBoardEntity? boardEntity = await userBoardRepository.RetrieveAsync(userId, cancellationToken);
        if (boardEntity == null)
            throw new ArgumentException($"Board with user id {userId} not found");
        
        UserEntity? userEntity = await userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");

        boardEntity.Mood = board.Mood;
        boardEntity.UpdatedAt = DateTime.UtcNow;
        
        await userBoardRepository.UpdateAsync(boardEntity, cancellationToken);

        return await MapBoard(boardEntity, boardEntity.User, cancellationToken);
    }

    #region Helper Methods

    private async Task<bool> SectionExistsAsync(long boardId, BoardSectionType sectionType, CancellationToken cancellationToken)
    {
        return await sectionRepository.SectionExistsAsync(boardId, sectionType, cancellationToken);
    }
    
    private async Task<BoardDetailsDto> MapBoard(
        UserBoardEntity boardEntity, 
        UserEntity userEntity,
        CancellationToken cancellationToken)
    {
        List<SectionDetailsDto> sections = new List<SectionDetailsDto>();
        IEnumerable<BoardSectionEntity> sectionEntities
            = await sectionRepository.GetForBoardAsync(boardEntity.Id, cancellationToken);
        IEnumerable<UserInterestEntity> interestEntities 
            = await interestRepository.GetAllInterestsForBoardAsync(boardEntity.Id, cancellationToken);
        
        var receivedInterests = interestEntities.ToList();
        
        foreach (BoardSectionEntity sectionEntity in sectionEntities.Where(s => s.IsEnabled).OrderBy(s => s.Position))
        {
            switch (sectionEntity.Type)
            {
                case BoardSectionType.About:
                    sections.Add(new SectionDetailsDto()
                    {
                        Id = sectionEntity.Id, 
                        BoardId = sectionEntity.BoardId, 
                        Title = sectionEntity.Title, 
                        Position = sectionEntity.Position, 
                        Type = sectionEntity.Type, 
                        Text = boardEntity.AboutMe ?? "",
                        SettingsJson = sectionEntity.SettingsJson,
                        
                    });
                    break;
                case BoardSectionType.Interests:
                    List<InterestDetailsDto> interests = receivedInterests.Select(interest => 
                        new InterestDetailsDto(
                            interest.Id, 
                            interest.Category, 
                            interest.Text ?? string.Empty)).ToList();
                    sections.Add(new SectionDetailsDto()
                    {
                        Id = sectionEntity.Id, 
                        BoardId = sectionEntity.BoardId, 
                        Title = sectionEntity.Title, 
                        Position = sectionEntity.Position, 
                        Type = sectionEntity.Type, 
                        Text = "",  
                        Interests = interests,
                        SettingsJson = sectionEntity.SettingsJson,
                    });
                    break;
                case BoardSectionType.Friends:
                    break;
                case BoardSectionType.Photos:
                    break;
                case BoardSectionType.Posts:
                    break;
            }
        }

        return new BoardDetailsDto(
            boardEntity.Id,
            userEntity.Id,
            userEntity.DisplayName ?? "New Name",
            userEntity.DateOfBirth,
            userEntity.Gender,
            boardEntity.Mood,
            boardEntity.University?.Name,
            sections);
    }
    
    #endregion
    
}