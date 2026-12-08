using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface ISolicitudService
{
    Task<PagedResult<Solicitud>> ObtenerPaginaAsync(int pagina, int idUsuarioEjecutor);
    Task<Solicitud?> ObtenerPorIdAsync(int idSolicitud, int idUsuarioEjecutor);
    Task<SolicitudOpciones> ObtenerOpcionesAsync(int idUsuarioEjecutor);
    Task<SolicitudOperacionResultado> CrearAsync(SolicitudEntrada entrada, int idUsuarioEjecutor);
    Task<SolicitudOperacionResultado> ActualizarAsync(int idSolicitud, SolicitudEntrada entrada, int idUsuarioEjecutor);
    Task<SolicitudOperacionResultado> EliminarAsync(int idSolicitud, int idUsuarioEjecutor);
}
