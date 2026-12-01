using Fable.Domain.Enums;

namespace Fable.Application.Models;

public record RegisterDto(
    string DisplayName,
    string UserName,
    Gender Gender,
    DateOnly DateOfBirth,
    string Telephone,
    string Email,
    string Password
);