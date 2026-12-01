using Fable.Domain.Enums;

namespace Fable.Application.Models.User;

public record UserDto(
    Guid Id,
    string DisplayName,
    string UserName,
    Gender Gender,
    Role Role,
    DateOnly DateOfBirth,
    string Email,
    string Telephone
);