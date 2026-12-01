using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Repository;

public interface IDesgloseSolicitudRepository
{
    Task<PagedResult<DesgloseSolicitud>> ObtenerPaginaAsync(int idSolicitud, int pagina, int tamanoPagina);
    Task<DesgloseSolicitud?> ObtenerPorIdAsync(int idSolicitud, int mes, int anio);
    Task<bool> ExisteAsync(int idSolicitud, int mes, int anio, int? mesOriginal = null, int? anioOriginal = null);
    Task<bool> SolicitudExisteAsync(int idSolicitud);
    Task<bool> SolicitudTieneParticipacionAprobadaAsync(int idSolicitud);
    Task CrearAsync(DesgloseSolicitud desglose);
    Task<bool> ActualizarAsync(DesgloseSolicitud desglose, int mesOriginal, int anioOriginal);
    Task<bool> EliminarAsync(int idSolicitud, int mes, int anio);
}
