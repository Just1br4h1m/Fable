using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fable.Infrastructure.Configurations;

public sealed class UserInterestConfiguration: IEntityTypeConfiguration<UserInterestEntity>
{
    public void Configure(EntityTypeBuilder<UserInterestEntity> builder)
    {
        builder
            .Property(u => u.Id)
            .ValueGeneratedOnAdd();

        builder
            .Property(u => u.Category)
            .HasConversion<string>();
        
        builder
            .HasOne(u => u.Board)
            .WithMany(u => u.Interests)
            .HasForeignKey(u => u.BoardId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}