using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;
using System.ComponentModel.DataAnnotations;

namespace AdministracionSolicitudes.API.Services;

public sealed class UsuarioService : IUsuarioService
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordEncryptionService _passwordEncryptionService;

    public UsuarioService(IUsuarioRepository usuarioRepository, IPasswordEncryptionService passwordEncryptionService)
    {
        _usuarioRepository = usuarioRepository;
        _passwordEncryptionService = passwordEncryptionService;
    }

    public Task<bool> EsUsuarioActivoAsync(int idUsuario) => _usuarioRepository.EsUsuarioActivoAsync(idUsuario);

    public Task<PagedResult<UsuarioRespuesta>> ObtenerPaginaAsync(int pagina, int tamanoPagina, int idUsuarioEjecutor)
    {
        if (pagina < 1 || tamanoPagina is < 1 or > 10)
            throw new ArgumentOutOfRangeException(nameof(pagina), "Paginación inválida.");
        return _usuarioRepository.ObtenerPaginaAsync(pagina, tamanoPagina, idUsuarioEjecutor);
    }

    public Task<UsuarioRespuesta?> ObtenerPorIdAsync(int idUsuario, int idUsuarioEjecutor)
        => _usuarioRepository.ObtenerPorIdAsync(idUsuario, idUsuarioEjecutor);

    public async Task<UsuarioOperacionResultado> CrearAsync(UsuarioEntrada entrada, int idUsuarioEjecutor)
    {
        var error = ValidarEntrada(entrada);
        if (error is not null) return new(UsuarioOperacionEstado.Validacion, error);
        var usuario = PrepararUsuario(entrada);
        var resultado = await _usuarioRepository.CrearAsync(usuario, idUsuarioEjecutor);
        return ConvertirResultado(resultado, "Usuario creado correctamente.");
    }

    public async Task<UsuarioOperacionResultado> ActualizarAsync(int idUsuario, UsuarioEntrada entrada, int idUsuarioEjecutor)
    {
        var error = ValidarEntrada(entrada);
        if (error is not null) return new(UsuarioOperacionEstado.Validacion, error);
        var usuario = PrepararUsuario(entrada);
        usuario.IdUsuario = idUsuario;
        var resultado = await _usuarioRepository.ActualizarAsync(usuario, idUsuarioEjecutor);
        return ConvertirResultado(resultado, "Usuario actualizado correctamente.");
    }

    public async Task<UsuarioOperacionResultado> CambiarEstadoAsync(
        int idUsuario, UsuarioEstadoEntrada entrada, int idUsuarioEjecutor)
    {
        if (!Enum.IsDefined(entrada.Estado))
            return new(UsuarioOperacionEstado.Validacion, "Estado de usuario inválido.");
        var resultado = await _usuarioRepository.CambiarEstadoAsync(idUsuario, entrada.Estado, idUsuarioEjecutor);
        return ConvertirResultado(resultado, "Estado del usuario actualizado correctamente.");
    }

    public async Task<UsuarioOperacionResultado> EliminarAsync(int idUsuario, int idUsuarioEjecutor)
    {
        var resultado = await _usuarioRepository.EliminarAsync(idUsuario, idUsuarioEjecutor);
        return ConvertirResultado(resultado, "Usuario eliminado correctamente.");
    }

    private Usuario PrepararUsuario(UsuarioEntrada entrada)
    {
        var cifrado = _passwordEncryptionService.Encrypt(entrada.Contrasena);
        return new Usuario
        {
            NombreUsuario = entrada.NombreUsuario.Trim(),
            NombreCompleto = entrada.NombreCompleto.Trim(),
            Correo = entrada.Correo.Trim(),
            Estado = entrada.Estado,
            ContrasenaCifrada = cifrado.EncryptedPassword,
            NonceContrasena = cifrado.Nonce,
            TagContrasena = cifrado.Tag
        };
    }

    private static string? ValidarEntrada(UsuarioEntrada entrada)
    {
        if (string.IsNullOrWhiteSpace(entrada.NombreUsuario)
            || string.IsNullOrWhiteSpace(entrada.NombreCompleto)
            || string.IsNullOrWhiteSpace(entrada.Correo)
            || string.IsNullOrWhiteSpace(entrada.Contrasena)
            || (int)entrada.Estado == 0)
            return "Todos los datos son requeridos.";
        if (!Enum.IsDefined(entrada.Estado)) return "Estado de usuario inválido.";
        if (entrada.NombreUsuario.Trim().Length > 100)
            return "El nombre de usuario no puede superar los 100 caracteres.";
        if (entrada.NombreCompleto.Trim().Length > 200)
            return "El nombre completo no puede superar los 200 caracteres.";
        if (entrada.Correo.Trim().Length > 200)
            return "El correo no puede superar los 200 caracteres.";
        if (!new EmailAddressAttribute().IsValid(entrada.Correo.Trim()))
            return "Ingrese un correo electrónico válido.";
        return null;
    }

    private static UsuarioOperacionResultado ConvertirResultado(UsuarioPersistenciaResultado resultado, string mensajeExito)
    {
        var mensaje = resultado.Estado switch
        {
            UsuarioOperacionEstado.Exito => mensajeExito,
            UsuarioOperacionEstado.NoEncontrado => "Usuario no encontrado.",
            UsuarioOperacionEstado.Duplicado => "Ya existe un usuario con ese nombre de usuario o correo.",
            UsuarioOperacionEstado.DatosRelacionados => "No se puede eliminar un registro con datos relacionados.",
            _ => throw new InvalidOperationException("Resultado de persistencia no reconocido.")
        };
        return new(resultado.Estado, mensaje, resultado.Usuario);
    }
}
