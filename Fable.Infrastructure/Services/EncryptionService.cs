using System.Security.Cryptography;
using System.Text;
using Fable.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace Fable.Infrastructure.Services;

public class EncryptionService(IConfiguration configuration) : IEncryptionService
{
    private readonly string _encryptionPassword = configuration.GetValue<string>("Encryption:Password") ??
                                    throw new InvalidOperationException("Encryption Password is missing");
    
    private const int KeyLengthBits = 256;
    private const int SaltLengthBytes = 16;
    private const int IvLengthBytes = 16;
    private const int TagLengthBits = 128;
    private const int Pbkdf2Iterations = 65536;

    public string Encrypt(string plainText)
    {
        byte[] salt = GetRandomBytes(SaltLengthBytes);
        byte[] iv = GetRandomBytes(IvLengthBytes);
        byte[] key = DeriveKey(_encryptionPassword, salt, Pbkdf2Iterations, KeyLengthBits);

        GcmBlockCipher cipher = new GcmBlockCipher(new Org.BouncyCastle.Crypto.Engines.AesEngine());
        AeadParameters parameters = new AeadParameters(new KeyParameter(key), TagLengthBits, iv, null);
        
        cipher.Init(true, parameters);
        
        byte[] inputBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] cipherText = new byte[cipher.GetOutputSize(inputBytes.Length)];

        int len = cipher.ProcessBytes(inputBytes, 0, inputBytes.Length, cipherText, 0);
        cipher.DoFinal(cipherText, len);
        
        byte[] result = new byte[iv.Length + cipherText.Length + salt.Length];
        Buffer.BlockCopy(iv, 0, result, 0, iv.Length);
        Buffer.BlockCopy(cipherText, 0, result, iv.Length, cipherText.Length);
        Buffer.BlockCopy(salt, 0, result, iv.Length + cipherText.Length, salt.Length);
        
        return Convert.ToBase64String(result);
    }

    public string Decrypt(string cipherText)
    {
        byte[] input = Convert.FromBase64String(cipherText);
        
        byte[] iv = new byte[IvLengthBytes];
        byte[] cipherTextBytes = new byte[input.Length - IvLengthBytes - SaltLengthBytes];
        byte[] salt = new byte[SaltLengthBytes];
        
        Buffer.BlockCopy(input, 0, iv, 0, iv.Length);
        Buffer.BlockCopy(input, iv.Length, cipherTextBytes, 0, cipherTextBytes.Length);
        Buffer.BlockCopy(input, iv.Length + cipherTextBytes.Length , salt , 0, salt.Length);
        
        byte[] key = DeriveKey(_encryptionPassword, salt, Pbkdf2Iterations, KeyLengthBits);
        
        GcmBlockCipher cipher = new GcmBlockCipher(new Org.BouncyCastle.Crypto.Engines.AesEngine());
        AeadParameters parameters = new AeadParameters(new KeyParameter(key), TagLengthBits, iv, null);
        
        cipher.Init(false, parameters);
        
        byte[] plainText = new byte[cipher.GetOutputSize(cipherTextBytes.Length)];
        
        int len = cipher.ProcessBytes(cipherTextBytes, 0, cipherTextBytes.Length, plainText, 0);
        cipher.DoFinal(plainText, len);
        
        return Encoding.UTF8.GetString(plainText).TrimEnd('\0');
    }

    private byte[] DeriveKey(string password, byte[] salt, int pbkdf2Iterations, int keyLengthBits)
    {
        var gen = new Pkcs5S2ParametersGenerator(new Sha256Digest());
        gen.Init(PbeParametersGenerator.Pkcs5PasswordToBytes(password.ToCharArray()), salt, pbkdf2Iterations);

        KeyParameter keyParam = (KeyParameter)gen.GenerateDerivedMacParameters(keyLengthBits);
        return keyParam.GetKey();
    }

    private byte[] GetRandomBytes(int length)
    {
        byte[] bytes = new byte[length];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return bytes;
    }
}