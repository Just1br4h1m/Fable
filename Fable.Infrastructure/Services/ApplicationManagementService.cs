using AutoMapper;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models.University;
using Fable.Domain.Entities;

namespace Fable.Infrastructure.Services;

public sealed class ApplicationManagementService(
    IMapper mapper,
    IUniversityRepository universityRepository
): IApplicationManagementService
{
    
    public async Task<UniversityDetailsDto> AddNewUniversityAsync(UniversityDto university, CancellationToken cancellationToken)
    {
        UniversityEntity universityEntity = mapper.Map<UniversityEntity>(university);
        await universityRepository.CreateAsync(universityEntity, cancellationToken);
        
        return mapper.Map<UniversityDetailsDto>(universityEntity);
    }

    public async Task<UniversityDetailsDto> GetUniversityAsync(Guid universityId, CancellationToken cancellationToken)
    {
        UniversityEntity? universityEntity 
            = await universityRepository.GetByIdAsync(universityId, cancellationToken);
        
        if (universityEntity == null)
            throw new Exception($"University with id {universityId} not found");
        
        return mapper.Map<UniversityDetailsDto>(universityEntity);
    }

    public async Task<IEnumerable<UniversityDetailsDto>> GetUniversitiesAsync(CancellationToken cancellationToken)
    {
        IEnumerable<UniversityEntity> universityEntities
            = await universityRepository.GetAllAsync(cancellationToken);
        
        return mapper.Map<IEnumerable<UniversityDetailsDto>>(universityEntities);
    }
}