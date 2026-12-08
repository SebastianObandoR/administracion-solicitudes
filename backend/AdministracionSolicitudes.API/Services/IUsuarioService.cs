using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface IUsuarioService
{
    Task<bool> EsUsuarioActivoAsync(int idUsuario);
    Task<PagedResult<UsuarioRespuesta>> ObtenerPaginaAsync(int pagina, int tamanoPagina, int idUsuarioEjecutor);
    Task<UsuarioRespuesta?> ObtenerPorIdAsync(int idUsuario, int idUsuarioEjecutor);
    Task<UsuarioOperacionResultado> CrearAsync(UsuarioEntrada entrada, int idUsuarioEjecutor);
    Task<UsuarioOperacionResultado> ActualizarAsync(int idUsuario, UsuarioEntrada entrada, int idUsuarioEjecutor);
    Task<UsuarioOperacionResultado> CambiarEstadoAsync(int idUsuario, UsuarioEstadoEntrada entrada, int idUsuarioEjecutor);
    Task<UsuarioOperacionResultado> EliminarAsync(int idUsuario, int idUsuarioEjecutor);
}
