using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Repository;

public interface IReporteTareasUsuarioRepository
{
    Task<IReadOnlyList<TareaReporte>> ObtenerPorUsuarioMesAsync(int idUsuario, DateTime desde, DateTime hasta);
    Task<IReadOnlyList<UsuarioOpcion>> ObtenerUsuariosAsync();
}