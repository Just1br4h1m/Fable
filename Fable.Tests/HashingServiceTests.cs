using Fable.Domain.Entities;
using Fable.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Fable.Tests;

public sealed class HashingServiceTests
{
    private const string DefaultKey = "super-secret-test-key-for-hmac-sha256-32bytes!";

    private static HashingService CreateService(string? key = DefaultKey)
    {
        var configValues = new Dictionary<string, string?>();
        if (key is not null)
        {
            configValues["AppSettings:Key"] = key;
        }

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        return new HashingService(configuration);
    }

    [Fact]
    public void Constructor_WhenAppSettingsKeyIsMissing_ThrowsInvalidOperationException()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([])
            .Build();

        Assert.Throws<InvalidOperationException>(() => new HashingService(configuration));
    }

    [Fact]
    public void HashPassword_ProducesNonEmptySaltedHash_DifferentEachCall()
    {
        HashingService service = CreateService();
        UserEntity user = new() { Id = Guid.NewGuid(), DisplayName = "TestUser" };

        string hash1 = service.HashPassword(user, "P@ssword123!");
        string hash2 = service.HashPassword(user, "P@ssword123!");

        Assert.False(string.IsNullOrWhiteSpace(hash1));
        Assert.False(string.IsNullOrWhiteSpace(hash2));
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void ValidatePassword_WithMatchingPassword_ReturnsTrue()
    {
        HashingService service = CreateService();
        UserEntity user = new() { Id = Guid.NewGuid(), DisplayName = "TestUser" };
        const string password = "ThisIsAPassword!";

        string hash = service.HashPassword(user, password);
        bool isValid = service.ValidatePassword(user, password, hash);

        Assert.True(isValid);
    }

    [Fact]
    public void ValidatePassword_WithWrongPassword_ReturnsFalse()
    {
        HashingService service = CreateService();
        UserEntity user = new() { Id = Guid.NewGuid(), DisplayName = "TestUser" };

        string hash = service.HashPassword(user, "RightPassword123!");
        bool isValid = service.ValidatePassword(user, "WrongPassword123!", hash);

        Assert.False(isValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null!)]
    public void ComputeDeterministicHash_WhenNullOrWhitespace_ReturnsEmptyString(string? input)
    {
        HashingService service = CreateService();

        string result = service.ComputeDeterministicHash(input!);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void ComputeDeterministicHash_SameInputAndKey_ReturnsConsistentLowercaseHex()
    {
        HashingService service = CreateService();

        string hash1 = service.ComputeDeterministicHash("user@example.com");
        string hash2 = service.ComputeDeterministicHash("user@example.com");

        Assert.Equal(hash1, hash2);
        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1.ToLowerInvariant(), hash1);
    }

    [Fact]
    public void ComputeDeterministicHash_DifferentInputsOrKeys_ReturnDifferentHashes()
    {
        HashingService service = CreateService("key-one");
        HashingService differentKeyService = CreateService("key-two");

        string hashA = service.ComputeDeterministicHash("alice@example.com");
        string hashB = service.ComputeDeterministicHash("bob@example.com");
        string hashDifferentKey = differentKeyService.ComputeDeterministicHash("alice@example.com");

        Assert.NotEqual(hashA, hashB);
        Assert.NotEqual(hashA, hashDifferentKey);
    }

    [Fact]
    public void Constructor_UsingMockConfiguration_WorksWithSectionSetup()
    {
        var sectionMock = new Mock<IConfigurationSection>();
        sectionMock.Setup(s => s.Value).Returns(DefaultKey);

        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c.GetSection("AppSettings:Key")).Returns(sectionMock.Object);

        HashingService service = new(configMock.Object);
        string hash = service.ComputeDeterministicHash("test@example.com");

        Assert.Equal(64, hash.Length);
    }
}