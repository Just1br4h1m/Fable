using Fable.Application.Abstractions.Repositories;
using Fable.Application.Models.Board;
using Fable.Domain.Entities;
using Fable.Domain.Enums;
using Fable.Infrastructure.Services;
using Moq;

namespace Fable.Tests;

public class BoardManagementTests
{
    private readonly BoardManagementService _service;
    
    private readonly Mock<IBoardSectionRepository>  _mockSectionRepository = new Mock<IBoardSectionRepository>();
    private readonly Mock<IUserRepository> _mockUserRepository = new Mock<IUserRepository>();
    private readonly Mock<IUserBoardRepository> _mockUserBoardRepository = new Mock<IUserBoardRepository>();
    private readonly Mock<IUserInterestRepository> _mockInterestRepository = new Mock<IUserInterestRepository>();

    public BoardManagementTests()
    {
        _service = new BoardManagementService(
            _mockSectionRepository.Object,
            _mockUserRepository.Object,
            _mockUserBoardRepository.Object,
            _mockInterestRepository.Object
        );
    }

    [Fact]
    public async Task CreateNewBoardAsync_ShouldReturnException_WhenUserDoesNotExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();

        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateNewBoardAsync(userId, CancellationToken.None));
        
        Assert.Equal($"User with id {userId} not found", ex.Message);
    }

    [Fact]
    public async Task CreateNewBoardAsync_ShouldReturnException_WhenUserAlreadyHasBoard()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity() {  Id = userId };
        UserBoardEntity userBoardEntity = new UserBoardEntity() { UserId = userId };
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(u => u.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userBoardEntity);
        
        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateNewBoardAsync(userId, It.IsAny<CancellationToken>()));
        
        Assert.Equal($"User with id {userId} already has a board", ex.Message);
    }
    
    [Fact]
    public async Task CreateNewBoardAsync_ShouldCreateNewBoard()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new UserEntity() {  Id = userId };
        UserBoardEntity boardEntity = new UserBoardEntity() { UserId = userId };

        UserBoardEntity? capturedBoard = null!;
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(u => u.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserBoardEntity?)null);
        
        _mockUserBoardRepository
            .Setup(u => u.CreateAsync(It.IsAny<UserBoardEntity>(), It.IsAny<CancellationToken>()))
            .Callback<UserBoardEntity, CancellationToken>((userBoard, _) => capturedBoard = userBoard)
            .Returns(Task.CompletedTask);
        
        //Map Board Mock Start
        _mockSectionRepository
            .Setup(u => u.GetForBoardAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        
        _mockInterestRepository
            .Setup(u => u.GetAllInterestsForBoardAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        //Map Board Mock End

        //Act
        var result = await _service.CreateNewBoardAsync(userId, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.NotNull(capturedBoard);
        Assert.Equal(userId, result.UserId);
        Assert.Equal(userId, capturedBoard.UserId);
    }
    
    [Fact]
    public async Task AddSectionToBoardAsync_ShouldThrowException_WhenBoardDoesNotExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        BoardSectionType type = BoardSectionType.About;
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserBoardEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.AddSectionAsync(userId, type,It.IsAny<CancellationToken>()));
        Assert.Equal($"Board with user id {userId} not found", ex.Message);
    }

    [Fact]
    public async Task AddSectionToBoardAsync_ShouldThrowException_WhenUserDoesNotExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        BoardSectionType type = BoardSectionType.About;
        
        UserBoardEntity boardEntity = new() { UserId = userId };
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.AddSectionAsync(userId, type, It.IsAny<CancellationToken>()));
        Assert.Equal($"User with id {userId} not found", ex.Message);
    }
    
    [Fact]
    public async Task AddSectionToBoardAsync_ShouldThrowException_WhenSectionAlreadyExists()
    {
        //Arrange
        long boardId = 194949;
        Guid userId = Guid.NewGuid();
        BoardSectionType sectionType = BoardSectionType.About;
        UserEntity userEntity = new() { Id = userId, DisplayName = "Test User" };
        
        UserBoardEntity boardEntity = new UserBoardEntity() { Id = boardId, UserId = userId };
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockSectionRepository
            .Setup(s => s.SectionExistsAsync(boardId, sectionType, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.AddSectionAsync(userId, sectionType, It.IsAny<CancellationToken>()));
        
        Assert.Equal($"Board with id {boardEntity.Id} and this type {sectionType} already exists", ex.Message);
    }
    
    [Fact]
    public async Task AddSectionToBoardAsync_ShouldThrowException_WhenEnumTypeIsInvalid()
    {
        //Arrange
        long boardId = 194949;
        Guid userId = Guid.NewGuid();
        BoardSectionType invalidSectionType = (BoardSectionType)10;
        UserEntity userEntity = new() { Id = userId, DisplayName = "Test User" };
        
        UserBoardEntity boardEntity = new UserBoardEntity() { Id = boardId, UserId = userId };
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockSectionRepository
            .Setup(s => s.SectionExistsAsync(boardId, invalidSectionType, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.AddSectionAsync(userId, invalidSectionType, It.IsAny<CancellationToken>()));
        Assert.Equal("Enum type doesn't exist", ex.Message);
    }
    
    [Fact]
    public async Task AddSectionToBoardAsync_ShouldAddSectionToBoard()
    {
        // Arrange
        long boardId = 194949;
        Guid userId = Guid.NewGuid();
        BoardSectionType sectionType = BoardSectionType.About;

        UserEntity userEntity = new() { Id = userId, DisplayName = "Test User" };
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity createdSection = new()
        {
            Id = Guid.NewGuid(),
            BoardId = boardId,
            Type = sectionType,
            Position = 0,
            IsEnabled = true
        };

        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);

        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);

        _mockSectionRepository
            .Setup(s => s.SectionExistsAsync(boardId, sectionType, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _mockSectionRepository
            .SetupSequence(s => s.GetForBoardAsync(boardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([])
            .ReturnsAsync([createdSection]);

        _mockSectionRepository
            .Setup(s => s.CreateAsync(
                It.Is<BoardSectionEntity>(sec =>
                    sec.BoardId == boardId &&
                    sec.Type == sectionType &&
                    sec.Position == 0),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockInterestRepository
            .Setup(i => i.GetAllInterestsForBoardAsync(boardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        // Act
        var result = await _service.AddSectionAsync(userId, sectionType, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.UserId);
        _mockSectionRepository.Verify(s => s.CreateAsync(
            It.Is<BoardSectionEntity>(sec => sec.BoardId == boardId && sec.Type == sectionType && sec.Position == 0),
            CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task UpdateSectionAsync_ShouldThrowException_WhenSectionNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardSectionEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateSectionAsync(userId, sectionId, It.IsAny<SectionUpdateDto>(), CancellationToken.None));
        Assert.Equal($"Section with id {sectionId} not found", ex.Message);
    }
    
    [Fact]
    public async Task UpdateSectionAsync_ShouldThrowException_WhenUserNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        BoardSectionEntity sectionEntity = new() { Id = sectionId };
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateSectionAsync(userId, sectionId, It.IsAny<SectionUpdateDto>(), CancellationToken.None));
        Assert.Equal($"User with id {userId} not found", ex.Message);
    }
    
    [Fact]
    public async Task UpdateSectionAsync_ShouldThrowException_WhenBoardNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        BoardSectionEntity sectionEntity = new() { Id = sectionId };
        UserEntity userEntity = new() { Id = userId };
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserBoardEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateSectionAsync(userId, sectionId, It.IsAny<SectionUpdateDto>(), CancellationToken.None));
        Assert.Equal($"Board with user id {userId} not found", ex.Message);
    }

    [Fact]
    public async Task UpdateSectionAsync_ShouldThrowException_WhenSectionDoesNotBelongToBoard()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long boardId = 192929;
        Guid sectionId = Guid.NewGuid();
        
        UserEntity userEntity = new() { Id = userId };
        
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity sectionEntity = new() { BoardId = 19000, Id = sectionId };
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        //Act && Assert
        UnauthorizedAccessException ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.UpdateSectionAsync(userId, sectionId, It.IsAny<SectionUpdateDto>(), CancellationToken.None));
        Assert.Equal("The section does not belong to this user's board", ex.Message);
    }
    
    [Fact]
    public async Task UpdateSectionAsync_ShouldThrowException_WhenPositionIsNegative()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long boardId = 192929;
        Guid sectionId = Guid.NewGuid();
        
        UserEntity userEntity = new() { Id = userId };
        
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity sectionEntity = new() { BoardId = boardId, Id = sectionId };
        
        SectionUpdateDto sectionUpdateDto = new() { Position = -1 };
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateSectionAsync(userId, sectionId, sectionUpdateDto, CancellationToken.None));
        Assert.Equal("Section position cannot be negative", ex.Message);
    }

    [Fact]
    public async Task UpdateSectionAsync_ShouldThrowException_WhenInterestCategoryNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        long boardId = 192929;
        BoardSectionType sectionType = BoardSectionType.Interests;
        InterestCategory interestCategory = (InterestCategory)50;
        
        UserEntity userEntity = new() { Id = userId };
        
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity sectionEntity = new() { BoardId = boardId, Id = sectionId, Type = sectionType };

        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        List<InterestUpdateDto> interests =
        [
            new(interestCategory, "Long Walks On the Beach")
        ];
        
        SectionUpdateDto sectionUpdateDto = new()
        {
            Position = 1,
            IsEnabled = true,
            SettingsJson = "Settings",
            Interests = interests
        };
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateSectionAsync(userId, sectionId, sectionUpdateDto, CancellationToken.None));
        Assert.Equal($"Unknown interest category: {interestCategory}", ex.Message);
    }

    [Fact]
    public async Task UpdateSectionAsync_ShouldUpdateInterestSection()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        long boardId = 192929;
        BoardSectionType sectionType = BoardSectionType.Interests;
        InterestCategory interestCategory = InterestCategory.General;
        
        
        UserEntity userEntity = new() { Id = userId };
        
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity sectionEntity = new() { BoardId = boardId, Id = sectionId, Type = sectionType };

        List<InterestUpdateDto> interests =
        [
            new(interestCategory, "Long Walks On the Beach")
        ];
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        SectionUpdateDto sectionUpdateDto = new()
        {
            Position = 1,
            IsEnabled = true,
            SettingsJson = "Settings",
            Interests = interests
        };
        
        List<UserInterestEntity>? capturedInterests = null;
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockInterestRepository
            .Setup(i => i.ReplaceForBoardAsync(
                boardId,
                It.Is<IReadOnlyCollection<UserInterestEntity>>(items => items.Count == 1),
                It.IsAny<CancellationToken>()))
            .Callback<long, IReadOnlyCollection<UserInterestEntity>, CancellationToken>((_, interestEntities, _) =>
            {
                capturedInterests = interestEntities.ToList();
            })
            .Returns(Task.CompletedTask);
        
        //Act
        var result = await _service.UpdateSectionAsync(userId, sectionId, sectionUpdateDto, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.NotNull(capturedInterests);
        Assert.Equal(interests[0].Text, capturedInterests[0].Text);
        Assert.Equal(result.Id, boardEntity.Id);
        Assert.Equal(result.UserId, userEntity.Id);
        Assert.Single(capturedInterests);
    }

    [Fact]
    public async Task UpdateSectionAsync_ShouldUpdateAboutSection()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        long boardId = 192929;
        BoardSectionType sectionType = BoardSectionType.About;
        
        UserEntity userEntity = new() { Id = userId };
        
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity sectionEntity = new() { BoardId = boardId, Id = sectionId, Type = sectionType };
        
        SectionUpdateDto sectionUpdateDto = new()
        {
            Title = "My About Page",
            Position = 1,
            IsEnabled = true,
            SettingsJson = "Settings"
        };

        BoardSectionEntity? capturedSectionEntity = null;
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockSectionRepository
            .Setup(s => s.UpdateAsync(It.IsAny<BoardSectionEntity>(), It.IsAny<CancellationToken>()))
            .Callback<BoardSectionEntity, CancellationToken>((section, _) => capturedSectionEntity = section);
        
        //Act
        var result = await _service.UpdateSectionAsync(userId, sectionId, sectionUpdateDto, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.NotNull(capturedSectionEntity);
        Assert.Equal(sectionUpdateDto.Title, capturedSectionEntity.Title);
    }
    
    [Fact]
    public async Task ToggleSection_ShouldThrowException_WhenSectionNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardSectionEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.ToggleSectionAsync(userId, sectionId, true, CancellationToken.None));
        Assert.Equal($"Section with id {sectionId} not found", ex.Message);
    }
    
    [Fact]
    public async Task ToggleSectionAsync_ShouldThrowException_WhenUserNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        BoardSectionEntity sectionEntity = new() { Id = sectionId };
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.ToggleSectionAsync(userId, sectionId, false, CancellationToken.None));
        Assert.Equal($"User with id {userId} not found", ex.Message);
    }

    [Fact]
    public async Task ToggleSectionAsync_ShouldThrowException_WhenBoardNotFound()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        BoardSectionEntity sectionEntity = new() { Id = sectionId };
        UserEntity userEntity = new() { Id = userId };
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserBoardEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.ToggleSectionAsync(userId, sectionId, false, CancellationToken.None));
        Assert.Equal($"Board with user id {userId} not found", ex.Message);
    }
    
    [Fact]
    public async Task ToggleSectionAsync_ShouldThrowException_WhenBoardIdsDontMatch()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        long boardId = 192929;
        
        UserEntity userEntity = new() { Id = userId };
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity sectionEntity = new() { BoardId = 19000, Id = sectionId };
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        //Act && Arrange
        UnauthorizedAccessException ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.ToggleSectionAsync(userId, sectionId, false, CancellationToken.None));
        Assert.Equal("The section does not belong to this user's board", ex.Message);
    }
    
    [Fact]
    public async Task ToggleSectionAsync_ShouldToggleSectionVisibility()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        Guid sectionId = Guid.NewGuid();
        
        long boardId = 192929;
        
        UserEntity userEntity = new() { Id = userId };
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        BoardSectionEntity sectionEntity = new() { BoardId = boardId, Id = sectionId };
        
        BoardSectionEntity? capturedSectionEntity = null;
        
        _mockSectionRepository
            .Setup(s => s.RetrieveAsync(sectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockSectionRepository
            .Setup(s => s.UpdateAsync(It.IsAny<BoardSectionEntity>(), It.IsAny<CancellationToken>()))
            .Callback<BoardSectionEntity, CancellationToken>((section, _) => capturedSectionEntity = section)
            .Returns(Task.CompletedTask);
        
        //Act 
        var result = await _service.ToggleSectionAsync(userId, sectionId, true, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.NotNull(capturedSectionEntity);
        Assert.Equal(sectionId, capturedSectionEntity.Id);
        Assert.Equal(boardId, capturedSectionEntity.BoardId);
        Assert.True(capturedSectionEntity.IsEnabled);
    }

    [Fact]
    public async Task GetDisabledSectionsAsync_ShouldReturnException_WhenBoardDoesntExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserBoardEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetDisabledSectionsAsync(userId, CancellationToken.None));
        Assert.Equal($"Board with user id {userId} not found", ex.Message);
    }
    
    [Fact]
    public async Task GetDisabledSectionsAsync_ShouldThrowException_WhenUserDoesntExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserBoardEntity boardEntity = new() { UserId = userId };
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetDisabledSectionsAsync(userId, CancellationToken.None));
        Assert.Equal($"User with id {userId} not found", ex.Message);
    }

    [Fact]
    public async Task GetDisabledSectionsAsync_ShouldReturnDisabledSections()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        UserEntity userEntity = new() { Id = userId };
        
        long boardId = 192929;
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId,  User = userEntity };

        IEnumerable<BoardSectionEntity> sectionEntities =
        [
            new() { Board = boardEntity, BoardId = boardId, IsEnabled = false },
            new() { Board = boardEntity, BoardId = boardId, IsEnabled = false },
            new() { Board = boardEntity, BoardId = boardId, IsEnabled = false },
            new() { Board = boardEntity, BoardId = boardId, IsEnabled = true },
            new() { Board = boardEntity, BoardId = boardId, IsEnabled = true },
        ];
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockSectionRepository
            .Setup(s => s.GetForBoardAsync(boardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sectionEntities);

        //Act
        var result = await _service.GetDisabledSectionsAsync(userId, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.Equal(3, result.Count());
    }
    
    [Fact]
    public async Task GetBoardAsync_ShouldReturnException_WhenBoardDoesntExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserBoardEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetBoardAsync(userId, CancellationToken.None));
        Assert.Equal($"Board with user id {userId} not found", ex.Message);
    }

    [Fact]
    public async Task GetBoardAsync_ShouldThrowException_WhenUserDoesntExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long boardId = 192929;
        
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId };
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.GetBoardAsync(userId, CancellationToken.None));
        Assert.Equal($"User with id {userId} not found", ex.Message);
    }
    
    [Fact]
    public async Task GetBoardAsync_ShouldGetBoard()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long boardId = 192929;
        
        UserEntity userEntity = new() { Id = userId };
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        //Act
        var result = await _service.GetBoardAsync(userId, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.Equal(boardId, result.Id);
        Assert.Equal(userEntity.Id, result.UserId);
    } 
    
    [Fact]
    public async Task UpdateBoardAsync_ShouldThrowException_WhenBoardDoesntExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserBoardEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateBoardAsync(userId, It.IsAny<BoardUpdateDto>(), CancellationToken.None));
        Assert.Equal($"Board with user id {userId} not found", ex.Message);
    }
    
    [Fact]
    public async Task UpdateBoardAsync_ShouldThrowException_WhenUserDoesntExist()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long boardId = 192929;
        
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId };
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        
        //Act && Assert
        ArgumentException ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateBoardAsync(userId, It.IsAny<BoardUpdateDto>(), CancellationToken.None));
        Assert.Equal($"User with id {userId} not found", ex.Message);
    }

    [Fact]
    public async Task UpdateBoardAsync_ShouldUpdateBoard()
    {
        //Arrange
        Guid userId = Guid.NewGuid();
        long boardId = 192929;
        
        UserEntity userEntity = new() { Id = userId };
        UserBoardEntity boardEntity = new() { Id = boardId, UserId = userId, User = userEntity };

        BoardUpdateDto updatedBoard = new BoardUpdateDto(UserMood.Annoyed);

        UserBoardEntity? capturedBoard = null;
        
        _mockUserBoardRepository
            .Setup(b => b.RetrieveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boardEntity);
        
        _mockUserRepository
            .Setup(u => u.GetAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userEntity);
        
        _mockUserBoardRepository
            .Setup(b => b.UpdateAsync(It.IsAny<UserBoardEntity>(), It.IsAny<CancellationToken>()))
            .Callback<UserBoardEntity, CancellationToken>((board, _) => capturedBoard = board)
            .Returns(Task.CompletedTask);
        
        //Act
        var result =  
            await _service.UpdateBoardAsync(userId, updatedBoard, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.NotNull(capturedBoard);
        Assert.Equal(boardId, capturedBoard.Id);
        Assert.Equal(UserMood.Annoyed, capturedBoard.Mood);
    }
}