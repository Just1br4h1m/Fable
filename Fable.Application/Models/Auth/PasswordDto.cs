namespace Fable.Application.Models;

public record PasswordDto(
    string PasswordSalt,
    string PasswordHash
);