using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public interface IReporteTareasUsuarioService
{
    Task<IReadOnlyList<UsuarioOpcion>> ObtenerUsuariosAsync(int usuarioId);
    Task<ReporteTareasUsuarioRespuesta> ObtenerPorUsuarioMesAsync(int idUsuario, int mes, int anio, int usuarioId);
}