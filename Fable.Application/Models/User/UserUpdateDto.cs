using Fable.Domain.Enums;

namespace Fable.Application.Models.User;

public record UserUpdateDto(
    string DisplayName,
    string UserName,
    Gender Gender,
    Role Role,
    DateOnly DateOfBirth,
    string Email,
    string Telephone
);
