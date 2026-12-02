using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Repository;

public interface ITareaRepository
{
    Task<PagedResult<Tarea>> ObtenerPaginaAsync(int idSolicitud, int pagina, int tamanoPagina);
    Task<Tarea?> ObtenerPorIdAsync(int idSolicitud, int idTarea);
    Task<IReadOnlyList<UsuarioOpcion>> ObtenerUsuariosAsync();
    Task<bool> SolicitudExisteAsync(int idSolicitud);
    Task<bool> UsuarioExisteAsync(int idUsuario);
    Task<int> CrearAsync(Tarea tarea);
    Task<bool> ActualizarAsync(Tarea tarea);
    Task<bool> EliminarAsync(int idSolicitud, int idTarea);
}