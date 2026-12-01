using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface IReporteFacturacionService
{
    Task<ReporteFacturacionRespuesta> ObtenerMensualAsync(int mes, int anio, int usuarioId);
}
