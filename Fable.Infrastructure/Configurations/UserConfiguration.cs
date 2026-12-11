using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fable.Infrastructure.Configurations;

public sealed class UserConfiguration: IEntityTypeConfiguration<UserEntity>
{
    void IEntityTypeConfiguration<UserEntity>.Configure(EntityTypeBuilder<UserEntity> builder)
    {
        builder
            .Property(u => u.Gender)
            .HasConversion<string>();
        
        builder
            .Property(u => u.Role)
            .HasConversion<string>();
        
        builder
            .HasIndex(u => u.EmailHash)
            .IsUnique();
        
        builder
            .HasIndex(u => u.TelephoneHash)
            .IsUnique();
        
        builder
            .HasIndex(u => u.UserNameHash)
            .IsUnique();
        
        builder
            .HasOne(u => u.Board)
            .WithOne(b => b.User)
            .HasForeignKey<UserBoardEntity>(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}