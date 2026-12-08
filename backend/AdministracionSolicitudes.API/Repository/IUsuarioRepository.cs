using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Repository;

public interface IUsuarioRepository
{
    Task<bool> EsUsuarioActivoAsync(int idUsuario);
    Task<PagedResult<UsuarioRespuesta>> ObtenerPaginaAsync(int pagina, int tamanoPagina, int idUsuarioEjecutor);
    Task<UsuarioRespuesta?> ObtenerPorIdAsync(int idUsuario, int idUsuarioEjecutor);
    Task<UsuarioPersistenciaResultado> CrearAsync(Usuario usuario, int idUsuarioEjecutor);
    Task<UsuarioPersistenciaResultado> ActualizarAsync(Usuario usuario, int idUsuarioEjecutor);
    Task<UsuarioPersistenciaResultado> CambiarEstadoAsync(int idUsuario, EstadoUsuario estado, int idUsuarioEjecutor);
    Task<UsuarioPersistenciaResultado> EliminarAsync(int idUsuario, int idUsuarioEjecutor);
}
