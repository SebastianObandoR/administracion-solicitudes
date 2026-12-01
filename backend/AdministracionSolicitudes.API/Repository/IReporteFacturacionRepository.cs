using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Repository;

public interface IReporteFacturacionRepository
{
    Task<IReadOnlyList<ReporteFacturacionMensual>> ObtenerMensualAsync(int mes, int anio);
}
