namespace AdministracionSolicitudes.API.Entities;

public enum SolicitudOperacionEstado
{
    Exito,
    Validacion,
    NoEncontrada,
    ConsecutivoDuplicado,
    DatosRelacionados,
    ReferenciaInvalida
}

public sealed record SolicitudPersistenciaResultado(
    SolicitudOperacionEstado Estado,
    Solicitud? Solicitud = null);

public sealed record SolicitudOperacionResultado(
    SolicitudOperacionEstado Estado,
    string Mensaje,
    Solicitud? Solicitud = null,
    IReadOnlyDictionary<string, string[]>? Errores = null);
