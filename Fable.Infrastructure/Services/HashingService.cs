using System.Security.Cryptography;
using System.Text;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Microsoft.Extensions.Configuration;

namespace Fable.Infrastructure.Services;

public sealed class HashingService: IHashingService
{
    private const int SALT_SIZE = 16;
    private readonly string _key;

    public HashingService(IConfiguration configuration)
    {
        _key = configuration.GetValue<string>("AppSettings:Key")
            ?? throw new InvalidOperationException("AppSettings Key is missing");
    }
    
    public PasswordDto CreateHashAndSalt(string password)
    {
        byte[] saltBytes = GenerateSalt();
        string hashedPassword = HashPassword(password, saltBytes);
        string base64Salt = Convert.ToBase64String(saltBytes);

        return new PasswordDto(base64Salt, hashedPassword);
    }

    public bool ValidatePassword(string password, string hash, string salt)
    {
        byte[] storedSaltBytes = Convert.FromBase64String(salt);
        byte[] enteredPasswordBytes = Encoding.UTF8.GetBytes(password);
        
        byte[] saltedPassword = new byte[enteredPasswordBytes.Length + storedSaltBytes.Length];
        Buffer.BlockCopy(enteredPasswordBytes, 0, saltedPassword, 0, enteredPasswordBytes.Length);
        Buffer.BlockCopy(storedSaltBytes, 0, saltedPassword, enteredPasswordBytes.Length, storedSaltBytes.Length);
        
        string enteredPasswordHash = HashPassword(password, storedSaltBytes);
        
        if (!string.Equals(enteredPasswordHash, hash))
            return false;
        
        return true;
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

    #region Helper methods

    static string HashPassword(string password, byte[] salt)
    {
        using (var sha256 = SHA256.Create())
        {
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[] saltedPassword = new byte[passwordBytes.Length + salt.Length];
            
            Buffer.BlockCopy(passwordBytes, 0, saltedPassword, 0, passwordBytes.Length);
            Buffer.BlockCopy(salt, 0, saltedPassword, passwordBytes.Length, salt.Length);
            
            byte[] hashedBytes = sha256.ComputeHash(saltedPassword);
            
            byte[] hashedPasswordWithSalt = new byte[hashedBytes.Length +  salt.Length];
            Buffer.BlockCopy(salt, 0, hashedPasswordWithSalt, 0, salt.Length);
            Buffer.BlockCopy(hashedBytes, 0, hashedPasswordWithSalt, salt.Length, hashedBytes.Length);
            
            return Convert.ToBase64String(hashedPasswordWithSalt);
        }
    }

    static byte[] GenerateSalt()
    {
        using (var rng = RandomNumberGenerator.Create())
        {
            byte[] salt = new byte[SALT_SIZE];
            rng.GetBytes(salt);
            return salt;
        }
    }

    #endregion 
}