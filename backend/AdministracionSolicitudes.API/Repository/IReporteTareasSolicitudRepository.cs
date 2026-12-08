using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Repository;

public interface IReporteTareasSolicitudRepository
{
    Task<IReadOnlyList<TareaReporte>> ObtenerPorSolicitudMesAsync(int idSolicitud, DateTime desde, DateTime hasta);
    Task<IReadOnlyList<Solicitud>> ObtenerSolicitudesAsync();
}