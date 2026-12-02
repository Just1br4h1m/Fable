using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fable.Infrastructure.Configurations;

public sealed class MemberConfiguration: IEntityTypeConfiguration<MemberEntity>
{
    public void Configure(EntityTypeBuilder<MemberEntity> builder)
    {
        builder
            .HasKey(m => m.Id);
        
        builder
            .Property(m => m.Id)
            .ValueGeneratedOnAdd();
        
        builder
            .HasIndex(m => new { m.UserId, m.RoomId})
            .IsUnique();
        
        builder
            .HasOne<UserEntity>(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder
            .HasOne<RoomEntity>()
            .WithMany()
            .HasForeignKey(m => m.RoomId)
            .OnDelete(DeleteBehavior.Cascade);
        
    }
}