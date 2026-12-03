using Fable.Application.Models;
using Fable.Infrastructure.Services;
using Microsoft.Extensions.Configuration;

namespace Fable.Tests;

public class HashingServiceTests
{
    private readonly HashingService _service;
    private const string Password = "SecretPassword123!";

    public HashingServiceTests()
    {
        var inMemorySettings = new Dictionary<string, string?> {
            {"AppSettings:Key", "this-is-the-secret-key"},
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
            
        _service = new HashingService(configuration);
    }

    [Fact]
    public void CreateHashAndSalt_ShouldCreateHashAndSalt()
    {
        //Act 
        PasswordDto result = _service.CreateHashAndSalt(Password);
        
        //Assert
        Assert.NotNull(result.PasswordHash);
        Assert.NotNull(result.PasswordSalt);
    }

    [Fact]
    public void ValidatePassword_ShouldBeTrue()
    {
        //Arrange
        PasswordDto generated = _service.CreateHashAndSalt(Password);
        
        //Act
        bool result = _service.ValidatePassword(Password, generated.PasswordHash, generated.PasswordSalt);
        
        //Assert
        Assert.True(result);
    }

    [Fact]
    public void ValidatePassword_ShouldBeFalse()
    {
        //Arrange
        PasswordDto generated = _service.CreateHashAndSalt(Password);
        
        //Act
        bool result = _service.ValidatePassword("Wrong Password", generated.PasswordHash, generated.PasswordSalt);
        
        //Assert
        Assert.False(result);
    }

    [Fact]
    public void ComputeDeterministicHash_ShouldReturnValue()
    {
        //Act
        string result = _service.ComputeDeterministicHash(Password);
        
        //Assert
        Assert.NotNull(result);
    }
    
    
}