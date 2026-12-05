using Fable.Application.Models.University;

namespace Fable.Application.Abstractions.Services;

public interface IApplicationManagementService
{
    //Universities and Course Management
    Task<UniversityDetailsDto> AddNewUniversityAsync(UniversityDto university, CancellationToken cancellationToken);
    Task<UniversityDetailsDto> GetUniversityAsync(Guid universityId, CancellationToken cancellationToken);
    Task<IEnumerable<UniversityDetailsDto>> GetUniversitiesAsync(CancellationToken cancellationToken);
    
    
}