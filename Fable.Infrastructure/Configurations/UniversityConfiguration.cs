using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fable.Infrastructure.Configurations;

public sealed class UniversityConfiguration: IEntityTypeConfiguration<UniversityEntity>
{
    public void Configure(EntityTypeBuilder<UniversityEntity> builder)
    {
        builder
            .HasIndex(u => u.Name)
            .IsUnique();
        
        builder
            .HasIndex(u => u.Abbreviation)
            .IsUnique();
        
        builder
            .HasMany(u => u.Boards)
            .WithOne(b => b.University)
            .HasForeignKey(b => b.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}