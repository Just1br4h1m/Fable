using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fable.Infrastructure.Configurations;

public sealed class RoomConfiguration: IEntityTypeConfiguration<RoomEntity>
{
    public void Configure(EntityTypeBuilder<RoomEntity> builder)
    {
        builder
            .HasKey(r => r.Id);
        
        builder
            .Property(r => r.Id)
            .ValueGeneratedOnAdd();

        builder
            .Property(r => r.Name)
            .HasMaxLength(200);
        
        builder
            .HasMany(r => r.Members)
            .WithOne()
            .HasForeignKey(r => r.RoomId);
        
    }
}