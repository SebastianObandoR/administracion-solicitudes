using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface IDesgloseSolicitudService
{
    Task<PagedResult<DesgloseSolicitud>?> ObtenerPaginaAsync(int idSolicitud, int pagina, int usuarioId);
    Task<DesgloseSolicitud?> ObtenerPorIdAsync(int idSolicitud, int mes, int anio, int usuarioId);
    Task<DesgloseOperacionResultado> CrearAsync(int idSolicitud, DesgloseSolicitudEntrada entrada, int usuarioId);
    Task<DesgloseOperacionResultado> ActualizarAsync(int idSolicitud, int mesOriginal, int anioOriginal, DesgloseSolicitudEntrada entrada, int usuarioId);
    Task<DesgloseOperacionResultado> EliminarAsync(int idSolicitud, int mes, int anio, int usuarioId);
}
