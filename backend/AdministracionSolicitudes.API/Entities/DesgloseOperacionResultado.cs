namespace AdministracionSolicitudes.API.Entities;

public enum DesgloseOperacionEstado
{
    Exito,
    Validacion,
    NoEncontrado,
    Duplicado,
    SolicitudNoEncontrada,
    DatosRelacionados,
    SolicitudAprobada
}

public sealed record DesgloseOperacionResultado(
    DesgloseOperacionEstado Estado,
    string Mensaje,
    DesgloseSolicitud? Desglose = null,
    IReadOnlyDictionary<string, string[]>? Errores = null);
