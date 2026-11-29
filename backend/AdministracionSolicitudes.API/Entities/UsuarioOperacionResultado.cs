namespace AdministracionSolicitudes.API.Entities;

public enum UsuarioOperacionEstado
{
    Exito,
    Validacion,
    NoEncontrado,
    Duplicado,
    DatosRelacionados
}

public sealed record UsuarioPersistenciaResultado(
    UsuarioOperacionEstado Estado,
    UsuarioRespuesta? Usuario = null);

public sealed record UsuarioOperacionResultado(
    UsuarioOperacionEstado Estado,
    string Mensaje,
    UsuarioRespuesta? Usuario = null);
