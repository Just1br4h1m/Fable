using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Repositories;

public interface IMemberRepository
{
    Task CreateAsync(MemberEntity memberEntity, CancellationToken cancellationToken);
    Task DeleteAsync(MemberEntity memberEntity, CancellationToken cancellationToken);
    Task<MemberEntity?> GetByIdAsync(long id, CancellationToken cancellationToken);
    Task<bool> IsMemberAsync(long memberId, long roomId, CancellationToken cancellationToken);
}