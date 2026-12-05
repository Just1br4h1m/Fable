using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fable.Infrastructure.Repositories;

internal sealed class UniversityRepository: IUniversityRepository
{
    private readonly FableContext _context;
    
    public UniversityRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(UniversityEntity universityEntity, CancellationToken cancellationToken)
    {
        _context.universities.Add(universityEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<UniversityEntity>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _context.universities
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<UniversityEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.universities
            .AsNoTracking()
            .Where(university => university.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task UpdateAsync(UniversityEntity universityEntity, CancellationToken cancellationToken)
    {
        EntityEntry entry = _context.universities.Attach(universityEntity);
        entry.State = EntityState.Modified;
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(UniversityEntity universityEntity, CancellationToken cancellationToken)
    {
        _context.universities.Remove(universityEntity);
        return _context.SaveChangesAsync(cancellationToken);
    }
}