using Fable.Domain.Entities;
using Fable.Domain.Enums;

namespace Fable.Application.Abstractions.Repositories;

public interface IBoardSectionRepository
{
    Task CreateAsync(BoardSectionEntity boardSection, CancellationToken cancellationToken);
    Task<BoardSectionEntity?> RetrieveAsync(Guid sectionId, CancellationToken cancellationToken);
    Task<IEnumerable<BoardSectionEntity>> GetForBoardAsync(long boardId, CancellationToken cancellationToken);
    Task<bool> SectionExistsAsync(long boardId, BoardSectionType sectionType, CancellationToken cancellationToken);
    Task DeleteAsync(BoardSectionEntity boardSection, CancellationToken cancellationToken);
    Task UpdateAsync(BoardSectionEntity boardSection, CancellationToken cancellationToken);
}