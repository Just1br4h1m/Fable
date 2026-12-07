using Fable.Domain.Enums;

namespace Fable.Application.Models.User;

public record UserUpdateDto(
    string DisplayName,
    string UserName,
    Gender Gender,
    DateOnly DateOfBirth,
    string Email,
    string Telephone
);
