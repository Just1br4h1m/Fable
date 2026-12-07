using Fable.Application.Models;
using Fable.Domain.Entities;

namespace Fable.Application.Abstractions.Services;

public interface IHashingService
{
    string HashPassword(UserEntity userEntity, string password);
    bool ValidatePassword(UserEntity userEntity,string password, string hashedPassword);
    string ComputeDeterministicHash(string text);
}