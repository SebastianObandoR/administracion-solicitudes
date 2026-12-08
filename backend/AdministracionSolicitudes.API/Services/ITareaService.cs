using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface ITareaService
{
    Task<PagedResult<Tarea>?> ObtenerPaginaAsync(int idSolicitud, int pagina, int usuarioId);
    Task<TareaOpciones?> ObtenerOpcionesAsync(int idSolicitud, int usuarioId);
    Task<Tarea?> ObtenerPorIdAsync(int idSolicitud, int idTarea, int usuarioId);
    Task<TareaOperacionResultado> CrearAsync(int idSolicitud, TareaEntrada entrada, int usuarioId);
    Task<TareaOperacionResultado> ActualizarAsync(int idSolicitud, int idTarea, TareaEntrada entrada, int usuarioId);
    Task<TareaOperacionResultado> EliminarAsync(int idSolicitud, int idTarea, int usuarioId);
}