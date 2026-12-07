using System.Security.Cryptography;
using System.Text;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Fable.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace Fable.Infrastructure.Services;

public sealed class HashingService(IConfiguration configuration) : IHashingService
{
    private readonly string _key = configuration.GetValue<string>("AppSettings:Key")
                                   ?? throw new InvalidOperationException("AppSettings Key is missing");
    
    private static readonly PasswordHasher<UserEntity> _passwordHasher = new();

    public string HashPassword(UserEntity userEntity, string password)
    {
        return _passwordHasher.HashPassword(userEntity, password);
    }

    public bool ValidatePassword(UserEntity userEntity, string password, string hashedPassword)
    {
        var result = _passwordHasher.VerifyHashedPassword(userEntity, hashedPassword, password);
        return result == PasswordVerificationResult.Success || 
               result == PasswordVerificationResult.SuccessRehashNeeded;
    }

    public string ComputeDeterministicHash(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) 
            return string.Empty;
        
        byte[] keyBytes = Encoding.UTF8.GetBytes(_key);
        byte[] messageBytes = Encoding.UTF8.GetBytes(text);
        
        byte[] hashBytes = HMACSHA256.HashData(keyBytes, messageBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
    
}