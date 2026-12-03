using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface IReporteTareasSolicitudService
{
    Task<IReadOnlyList<Solicitud>> ObtenerSolicitudesAsync(int usuarioId);
    Task<ReporteTareasSolicitudRespuesta> ObtenerReporteAsync(int idSolicitud, int mes, int anio, int usuarioId);
}