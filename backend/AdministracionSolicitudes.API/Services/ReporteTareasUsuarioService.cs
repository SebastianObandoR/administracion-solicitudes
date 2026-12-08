using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;

namespace AdministracionSolicitudes.API.Services;

public sealed class ReporteTareasUsuarioService : IReporteTareasUsuarioService
{
    private const string Modulo = "Reporte de tareas por usuario";
    private readonly IReporteTareasUsuarioRepository _repository;
    private readonly IBitacoraService _bitacora;

    public ReporteTareasUsuarioService(IReporteTareasUsuarioRepository repository, IBitacoraService bitacora)
    {
        _repository = repository;
        _bitacora = bitacora;
    }

    public async Task<IReadOnlyList<UsuarioOpcion>> ObtenerUsuariosAsync(int usuarioId)
    {
        try
        {
            return await _repository.ObtenerUsuariosAsync();
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<ReporteTareasUsuarioRespuesta> ObtenerPorUsuarioMesAsync(int idUsuario, int mes, int anio, int usuarioId)
    {
        try
        {
            var desde = new DateTime(anio, mes, 1);
            var items = await _repository.ObtenerPorUsuarioMesAsync(idUsuario, desde, desde.AddMonths(1));
            await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, "reporte de tareas por usuario");
            return new ReporteTareasUsuarioRespuesta
            {
                Items = items,
                TotalHoras = items.Sum(item => item.HorasInvertidas),
                IdUsuario = idUsuario,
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