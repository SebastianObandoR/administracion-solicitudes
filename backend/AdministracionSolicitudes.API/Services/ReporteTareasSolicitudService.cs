using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;

namespace AdministracionSolicitudes.API.Services;

public sealed class ReporteTareasSolicitudService : IReporteTareasSolicitudService
{
    private const string Modulo = "Reporte de tareas por solicitud";
    private readonly IReporteTareasSolicitudRepository _repository;
    private readonly IBitacoraService _bitacora;

    public ReporteTareasSolicitudService(IReporteTareasSolicitudRepository repository, IBitacoraService bitacora)
    {
        _repository = repository;
        _bitacora = bitacora;
    }

    public async Task<IReadOnlyList<Solicitud>> ObtenerSolicitudesAsync(int usuarioId)
    {
        try
        {
            return await _repository.ObtenerSolicitudesAsync();
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<ReporteTareasSolicitudRespuesta> ObtenerReporteAsync(int idSolicitud, int mes, int anio, int usuarioId)
    {
        try
        {
            var desde = new DateTime(anio, mes, 1);
            var items = await _repository.ObtenerPorSolicitudMesAsync(idSolicitud, desde, desde.AddMonths(1));
            await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, "reporte de tareas por solicitud");
            return new ReporteTareasSolicitudRespuesta
            {
                Items = items,
                TotalHoras = items.Sum(item => item.HorasInvertidas),
                IdSolicitud = idSolicitud,
                Mes = mes,
                Anio = anio
            };
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }
}