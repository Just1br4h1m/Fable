using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IUniversityRepository
{
    Task CreateAsync(UniversityEntity universityEntity, CancellationToken cancellationToken);
    Task<IEnumerable<UniversityEntity>> GetAllAsync(CancellationToken cancellationToken);
    Task<UniversityEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task UpdateAsync(UniversityEntity universityEntity, CancellationToken cancellationToken);
    Task DeleteAsync(UniversityEntity universityEntity, CancellationToken cancellationToken);
}