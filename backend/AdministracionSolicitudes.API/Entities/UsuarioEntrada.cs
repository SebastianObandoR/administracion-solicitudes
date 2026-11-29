namespace AdministracionSolicitudes.API.Entities;

public sealed class UsuarioEntrada
{
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;
    public EstadoUsuario Estado { get; set; }
}

public sealed class UsuarioEstadoEntrada
{
    public EstadoUsuario Estado { get; set; }
}
