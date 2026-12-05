using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fable.Infrastructure.Configurations;

public sealed class BoardSectionConfiguration: IEntityTypeConfiguration<BoardSectionEntity>
{
    void IEntityTypeConfiguration<BoardSectionEntity>.Configure(EntityTypeBuilder<BoardSectionEntity> builder)
    {
        builder
            .HasIndex(b => new {b.BoardId, b.Type})
            .IsUnique();
    }
}