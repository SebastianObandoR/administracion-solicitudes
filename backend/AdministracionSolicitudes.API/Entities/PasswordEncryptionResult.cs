namespace AdministracionSolicitudes.API.Entities;

public sealed record PasswordEncryptionResult(
    string EncryptedPassword,
    string Nonce,
    string Tag);
