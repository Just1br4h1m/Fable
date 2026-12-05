using AutoMapper;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Models.University;
using Fable.Domain.Entities;
using Fable.Infrastructure.Services;
using Moq;

namespace Fable.Tests;

public class ApplicationManagementTests
{
    private readonly ApplicationManagementService  _service;
    
    private readonly Mock<IMapper> _mapperMock = new Mock<IMapper>();
    private readonly Mock<IUniversityRepository> _mockUniversityRepository = new Mock<IUniversityRepository>();

    public ApplicationManagementTests()
    {
        _service = new ApplicationManagementService(
            _mapperMock.Object,
            _mockUniversityRepository.Object
        );
    }

    [Fact]
    public async Task AddNewUniversityAsync_ShouldAddNewUniversity()
    {
        //Arrange
        string universityName = "Open Source University";
        
        UniversityDto university = new UniversityDto(universityName, "ON", "United Kingdom", "Glasgow", "UK");
        UniversityEntity universityEntity = new UniversityEntity() { Name = universityName, Abbreviation = "ON" };
        UniversityDetailsDto returnedUniversity = new UniversityDetailsDto(Guid.NewGuid(), universityName, "ON", "United Kingdom", "Glasgow", "UK");
        
        _mapperMock
            .Setup(m => m.Map<UniversityEntity>(university))
            .Returns(universityEntity);

        _mockUniversityRepository
            .Setup(u => u.CreateAsync(universityEntity, It.IsAny<CancellationToken>()))
            .Callback<UniversityEntity, CancellationToken>((entity, _) => universityEntity = entity)
            .Returns(Task.CompletedTask);

        _mapperMock
            .Setup(m => m.Map<UniversityDetailsDto>(universityEntity))
            .Returns(returnedUniversity);
        
        //Act
        UniversityDetailsDto result 
            = await _service.AddNewUniversityAsync(university, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.Equal(universityName, result.Name);
        Assert.Equal(returnedUniversity.Id, result.Id);
        _mockUniversityRepository
            .Verify(u => u.CreateAsync(universityEntity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetUniversityAsync_ShouldThrowException_WhenUniversityDoesNotExist()
    {
        //Arrange
        Guid universityId = Guid.NewGuid();
        
        _mockUniversityRepository
            .Setup(m => m.GetByIdAsync(universityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UniversityEntity?)null);
        
        _mapperMock
            .Setup(m => m.Map<UniversityDetailsDto>(It.IsAny<UniversityEntity>()))
            .Returns(It.IsAny<UniversityDetailsDto>());
        
        //Act && Assert
        Exception ex = await Assert.ThrowsAsync<Exception>(async () => 
            await _service.GetUniversityAsync(universityId, CancellationToken.None));
        
        Assert.Equal($"University with id {universityId} not found", ex.Message);
    }

    [Fact]
    public async Task GetUniversityAsync_ShouldReturnUniversity()
    {
        //Arrange
        Guid universityId = Guid.NewGuid();
        string universityName = "Open Source University";
        
        UniversityEntity universityEntity = new UniversityEntity() { Name = universityName, Abbreviation = "ON" };
        UniversityDetailsDto returnedUniversity = new UniversityDetailsDto(Guid.NewGuid(), universityName, "ON", "United Kingdom", "Glasgow", "UK");
        
        _mockUniversityRepository
            .Setup(m => m.GetByIdAsync(universityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(universityEntity);
        
        _mapperMock
            .Setup(m => m.Map<UniversityDetailsDto>(universityEntity))
            .Returns(returnedUniversity);
        
        //Act
        UniversityDetailsDto result = await _service.GetUniversityAsync(universityId, CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.Equal(universityName, result.Name);
        Assert.Equal(returnedUniversity.Id, result.Id);
    }

    [Fact]
    public async Task GetUniversitiesAsync_ShouldReturnUniversities()
    {
        //Arrange
        IEnumerable<UniversityEntity> universities = new List<UniversityEntity>()
        {
            new UniversityEntity() { Name = "University A", Abbreviation = "A" },
            new UniversityEntity() { Name = "University B", Abbreviation = "B" },
            new UniversityEntity() { Name = "University C", Abbreviation = "C" },
        };

        IEnumerable<UniversityDetailsDto> returnedUniversities = new List<UniversityDetailsDto>()
        {
            new UniversityDetailsDto(Guid.NewGuid(), "University A", "A", "United Kingdom", "Glasgow", "UK"),
            new UniversityDetailsDto(Guid.NewGuid(), "University B", "B", "United Kingdom", "Glasgow", "UK"),
            new UniversityDetailsDto(Guid.NewGuid(), "University C", "C", "United Kingdom", "Glasgow", "UK"),
        };
        
        _mockUniversityRepository
            .Setup(u => u.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(universities);

        _mapperMock
            .Setup(m => m.Map<IEnumerable<UniversityDetailsDto>>(universities))
            .Returns(returnedUniversities);
        
        //Act
        var result = await _service.GetUniversitiesAsync(CancellationToken.None);
        
        //Assert
        Assert.NotNull(result);
        Assert.Equal(result.Count(), returnedUniversities.Count());
    }
}