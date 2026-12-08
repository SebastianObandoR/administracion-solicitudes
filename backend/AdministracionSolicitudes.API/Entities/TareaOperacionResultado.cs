namespace AdministracionSolicitudes.API.Entities;

public enum TareaOperacionEstado
{
    Exito,
    Validacion,
    NoEncontrado,
    SolicitudNoEncontrada,
    DatosRelacionados
}

public sealed record TareaOperacionResultado(
    TareaOperacionEstado Estado,
    string Mensaje,
    Tarea? Tarea = null,
    IReadOnlyDictionary<string, string[]>? Errores = null
);