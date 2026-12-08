using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface IPasswordEncryptionService
{
    PasswordEncryptionResult Encrypt(string password);
    bool Verify(string password, string encryptedPassword, string nonce, string tag);
}
