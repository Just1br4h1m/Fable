using Fable.Application.Models;

namespace Fable.Application.Abstractions.Services;

public interface IHashingService
{
    PasswordDto CreateHashAndSalt(string password);
    bool ValidatePassword(string password, string hash, string salt);
    string ComputeDeterministicHash(string text);
}