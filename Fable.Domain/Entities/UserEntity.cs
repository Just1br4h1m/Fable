using Fable.Domain.Enums;

namespace Fable.Domain.Entities;

public class UserEntity
{
    public Guid Id { get; set; }
    public string? DisplayName { get; set; }
    public string? UserName { get; set; }
    public string? UserNameHash { get; set; } = String.Empty;
    public Gender Gender { get; set; }
    public Role Role { get; set; }
    public DateOnly DateOfBirth { get; set; }
    
    public string Email { get; set; } = String.Empty;
    public string EmailHash { get; set; } = String.Empty;
    public string? Telephone { get; set; } = String.Empty;
    public string? TelephoneHash { get; set; } = String.Empty; 
    
    public string PasswordHash { get; set; } = String.Empty;
    
    public bool IsActive { get; set; } = true;
    public DateTimeOffset Created { get; set; } = DateTime.UtcNow;
    public DateTimeOffset LastActive { get; set; } = DateTime.UtcNow;
    public DateTimeOffset Modified { get; set; } = DateTime.UtcNow;
    
    public string? RefreshToken { get; set; }
    public DateTimeOffset? RefreshTokenExpiresAt { get; set; }

    public UserBoardEntity Board { get; set; } = null!;
}