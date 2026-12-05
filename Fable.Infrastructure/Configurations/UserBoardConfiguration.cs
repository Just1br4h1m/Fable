using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fable.Infrastructure.Configurations;

public sealed class UserBoardConfiguration: IEntityTypeConfiguration<UserBoardEntity>
{
    void IEntityTypeConfiguration<UserBoardEntity>.Configure(EntityTypeBuilder<UserBoardEntity> builder)
    {
        builder
            .Property(b => b.Id)
            .ValueGeneratedOnAdd();
        
        builder
            .HasIndex(b => b.UserId)
            .IsUnique();

        builder
            .Property(b => b.Mood)
            .HasConversion<string>();
        
        builder
            .HasMany(b => b.Interests)
            .WithOne()
            .HasForeignKey(b => b.UserBoardId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder
            .HasOne(b => b.University)
            .WithMany()
            .HasForeignKey(b => b.UniversityId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}