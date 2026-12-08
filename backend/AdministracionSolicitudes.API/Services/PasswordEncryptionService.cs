using AdministracionSolicitudes.API.Entities;
using System.Security.Cryptography;
using System.Text;

namespace AdministracionSolicitudes.API.Services;

public sealed class PasswordEncryptionService : IPasswordEncryptionService
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private readonly byte[] _key;

    public PasswordEncryptionService(IConfiguration configuration)
    {
        var encryptionKey = configuration["PasswordEncryption:Key"];
        if (string.IsNullOrWhiteSpace(encryptionKey))
            throw new InvalidOperationException("Clave AES no configurada.");

        _key = Convert.FromBase64String(encryptionKey);
        if (_key.Length != KeySize)
            throw new InvalidOperationException("La clave AES debe tener 32 bytes.");
    }

    public PasswordEncryptionResult Encrypt(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("La contraseña es requerida.", nameof(password));

        byte[] plainText = Encoding.UTF8.GetBytes(password);
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] cipherText = new byte[plainText.Length];
        byte[] tag = new byte[TagSize];
        try
        {
            using var aes = new AesGcm(_key, TagSize);
            aes.Encrypt(nonce, plainText, cipherText, tag);
            return new PasswordEncryptionResult(
                Convert.ToBase64String(cipherText),
                Convert.ToBase64String(nonce),
                Convert.ToBase64String(tag));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainText);
        }
    }

    public bool Verify(string password, string encryptedPassword, string nonce, string tag)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(encryptedPassword)
            || string.IsNullOrWhiteSpace(nonce) || string.IsNullOrWhiteSpace(tag))
            return false;

        byte[]? plainText = null;
        byte[]? passwordBytes = null;
        try
        {
            byte[] cipherText = Convert.FromBase64String(encryptedPassword);
            byte[] nonceBytes = Convert.FromBase64String(nonce);
            byte[] tagBytes = Convert.FromBase64String(tag);
            if (nonceBytes.Length != NonceSize || tagBytes.Length != TagSize)
                return false;

            plainText = new byte[cipherText.Length];
            passwordBytes = Encoding.UTF8.GetBytes(password);
            using var aes = new AesGcm(_key, TagSize);
            aes.Decrypt(nonceBytes, cipherText, tagBytes, plainText);
            return CryptographicOperations.FixedTimeEquals(plainText, passwordBytes);
        }
        catch (FormatException) { return false; }
        catch (CryptographicException) { return false; }
        finally
        {
            if (plainText is not null) CryptographicOperations.ZeroMemory(plainText);
            if (passwordBytes is not null) CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }
}
