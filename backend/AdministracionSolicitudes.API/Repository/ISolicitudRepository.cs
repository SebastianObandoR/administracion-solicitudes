using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Repository;

public interface ISolicitudRepository
{
    Task<PagedResult<Solicitud>> ObtenerPaginaAsync(int pagina, int idUsuarioEjecutor);
    Task<Solicitud?> ObtenerPorIdAsync(int idSolicitud, int idUsuarioEjecutor);
    Task<SolicitudOpciones> ObtenerOpcionesAsync(int idUsuarioEjecutor);
    Task<IReadOnlySet<DateTime>> ObtenerFeriadosAsync();
    Task<SolicitudPersistenciaResultado> CrearAsync(SolicitudEntrada entrada, int idUsuarioEjecutor);
    Task<SolicitudPersistenciaResultado> ActualizarAsync(int idSolicitud, SolicitudEntrada entrada, int idUsuarioEjecutor);
    Task<SolicitudPersistenciaResultado> EliminarAsync(int idSolicitud, int idUsuarioEjecutor);
}
