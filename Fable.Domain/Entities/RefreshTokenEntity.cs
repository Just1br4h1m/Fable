namespace Fable.Domain.Entities;

public class RefreshTokenEntity
{
    public int Id {  get; set; }
    public string Token {  get; set; } = string.Empty;
    public Guid UserId {  get; set; }
    public DateTime CreatedAt {  get; set; }
    public DateTime ExpiresAt {  get; set; }
    public DateTime? RevokedAt {  get; set; }
    
    public string? ReplacedByToken {  get; set; }
    
    public bool IsActive => RevokedAt is null && DateTime.UtcNow < ExpiresAt;
}