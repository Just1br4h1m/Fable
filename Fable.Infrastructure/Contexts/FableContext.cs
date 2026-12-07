using System.Reflection;
using Fable.Application.Abstractions.Services;
using Fable.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Fable.Infrastructure.Contexts;

public class FableContext: DbContext
{
    private readonly IEncryptionService _encryption;
    
    public DbSet<BoardSectionEntity> boardSections { get; set; }
    public DbSet<ConversationEntity> conversations { get; set; }
    public DbSet<MemberEntity> members { get; set; }
    public DbSet<MessageEntity> messages { get; set; }
    public DbSet<RoomEntity> rooms { get; set; }
    public DbSet<RefreshTokenEntity> refreshTokens { get; set; }
    public DbSet<UniversityEntity>  universities { get; set; }
    public DbSet<UserEntity> users { get; set; }
    public DbSet<UserBoardEntity> userBoards { get; set; }
    public DbSet<UserInterestEntity> userInterests { get; set; }
    
    public FableContext(DbContextOptions<FableContext> options, IEncryptionService encryption)
        : base(options)
    {
        _encryption = encryption;
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Automatically applies all configurations found in the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        
        modelBuilder.Entity<UserEntity>()
            .Property(u => u.DisplayName)
            .HasConversion(
                u => _encryption.Encrypt(u),
                u => _encryption.Decrypt(u)
            );
        
        modelBuilder.Entity<UserEntity>()
            .Property(u => u.UserName)
            .HasConversion(
                u => _encryption.Encrypt(u),
                u => _encryption.Decrypt(u)
            );
        
        modelBuilder.Entity<UserEntity>()
            .Property(u => u.Email)
            .HasConversion(
                u => _encryption.Encrypt(u),
                u => _encryption.Decrypt(u)
            );
        
        modelBuilder.Entity<UserEntity>()
            .Property(u => u.Telephone)
            .HasConversion(
                u => _encryption.Encrypt(u),
                u => _encryption.Decrypt(u)
            );
        
        modelBuilder.Entity<UserEntity>()
            .Property(u => u.DateOfBirth)
            .HasConversion(
                u => _encryption.Encrypt(u.ToString()),
                u => DateOnly.Parse(_encryption.Decrypt(u))
            );
    }
}