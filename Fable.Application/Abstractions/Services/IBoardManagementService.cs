using Fable.Application.Models.Board;
using Fable.Domain.Enums;

namespace Fable.Application.Abstractions.Services;

public interface IBoardManagementService
{
    Task<BoardDetailsDto> CreateNewBoardAsync(Guid userId, CancellationToken cancellationToken);
    Task<BoardDetailsDto> GetBoardAsync(Guid userId, CancellationToken cancellationToken);
    Task<BoardDetailsDto> UpdateBoardAsync(Guid userId, BoardUpdateDto board, CancellationToken cancellationToken);
    Task<BoardDetailsDto> AddSectionAsync(Guid userId, BoardSectionType sectionType, CancellationToken cancellationToken);
    Task<BoardDetailsDto> UpdateSectionAsync(Guid userId, Guid sectionId, SectionUpdateDto section, CancellationToken cancellationToken);
    Task<BoardDetailsDto> ToggleSectionAsync(Guid userId, Guid sectionId, bool toggle, CancellationToken cancellationToken);
    Task<List<SectionDetailsDto>> GetDisabledSectionsAsync(Guid userId, CancellationToken cancellationToken);
}