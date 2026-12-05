using Fable.Application.Abstractions.Repositories;
using Fable.Domain.Entities;
using Fable.Domain.Enums;
using Fable.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Fable.Infrastructure.Repositories;

internal sealed class BoardSectionRepository: IBoardSectionRepository
{
    private readonly FableContext _context;
    
    public BoardSectionRepository(FableContext context)
    {
        _context = context;
    }
    
    public Task CreateAsync(BoardSectionEntity boardSection, CancellationToken cancellationToken)
    {
        _context.boardSections.Add(boardSection);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<BoardSectionEntity?> RetrieveAsync(Guid sectionId, CancellationToken cancellationToken)
    {
        return await _context.boardSections
            .FirstOrDefaultAsync(b => b.Id == sectionId, cancellationToken);
    }

    public async Task<IEnumerable<BoardSectionEntity>> GetForBoardAsync(long boardId, CancellationToken cancellationToken)
    {
        return await _context.boardSections
            .AsNoTracking()
            .Where(b => b.BoardId == boardId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> SectionExistsAsync(long boardId, BoardSectionType sectionType, CancellationToken cancellationToken)
    {
        return await _context.boardSections
            .AsNoTracking()
            .AnyAsync(b => b.Type == sectionType && b.BoardId == boardId, cancellationToken);
    }

    public Task DeleteAsync(BoardSectionEntity boardSection, CancellationToken cancellationToken)
    {
        _context.boardSections.Remove(boardSection);
        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(BoardSectionEntity boardSection, CancellationToken cancellationToken)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}