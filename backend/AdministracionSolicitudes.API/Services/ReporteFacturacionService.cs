using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;

namespace AdministracionSolicitudes.API.Services;

public sealed class ReporteFacturacionService : IReporteFacturacionService
{
    private const string Modulo = "Reporte de facturacion mensual";
    private readonly IReporteFacturacionRepository _repository;
    private readonly IBitacoraService _bitacora;

    public ReporteFacturacionService(IReporteFacturacionRepository repository, IBitacoraService bitacora)
    {
        _repository = repository;
        _bitacora = bitacora;
    }

    public async Task<ReporteFacturacionRespuesta> ObtenerMensualAsync(int mes, int anio, int usuarioId)
    {
        try
        {
            var items = await _repository.ObtenerMensualAsync(mes, anio);
            await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, "reporte de facturacion mensual");
            return new ReporteFacturacionRespuesta
            {
                Items = items,
                TotalMonto = items.Sum(item => item.Monto),
                TotalIva = items.Sum(item => item.Iva),
                TotalGeneral = items.Sum(item => item.Total),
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
