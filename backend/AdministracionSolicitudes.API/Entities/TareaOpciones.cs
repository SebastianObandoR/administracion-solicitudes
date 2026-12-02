namespace AdministracionSolicitudes.API.Entities;

public sealed class UsuarioOpcion
{
    public int IdUsuario { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
}

public sealed class TareaOpciones
{
    public required IReadOnlyList<UsuarioOpcion> Usuarios { get; init; }
    public DateOnly FechaActual { get; init; }
}