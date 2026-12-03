using System.Security.Claims;
using AdministracionSolicitudes.API.Repository;
using AdministracionSolicitudes.API.Services;

namespace AdministracionSolicitudes.API;

public static class ReporteTareasUsuarioEndpoint
{
    public static void MapReporteTareasUsuarioEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reportes/tareas-usuario")
            .WithTags("TAR2 - Reporte de tareas por usuario")
            .RequireAuthorization();

        group.AddEndpointFilter(async (context, next) =>
        {
            var idUsuario = IdEjecutor(context.HttpContext.User);
            var usuarios = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            if (idUsuario <= 0 || !await usuarios.EsUsuarioActivoAsync(idUsuario))
                return Results.Json(new { mensaje = "Por favor inicie sesión para utilizar el sistema" }, statusCode: 401);
            return await next(context);
        });

        group.MapGet("/usuarios", async (ClaimsPrincipal usuario, IReporteTareasUsuarioService service)
            => Results.Ok(await service.ObtenerUsuariosAsync(IdEjecutor(usuario))));

        group.MapGet("", async (int? idUsuario, int? mes, int? anio, ClaimsPrincipal usuario, IReporteTareasUsuarioService service) =>
        {
            if (idUsuario is null or < 1 || mes is null or < 1 or > 12 || anio is null or < 2000 or > 2100)
                return Results.BadRequest(new { mensaje = "Debe indicar un usuario y un mes entre 1 y 12 y un anio entre 2000 y 2100" });
            return Results.Ok(await service.ObtenerPorUsuarioMesAsync(idUsuario.Value, mes.Value, anio.Value, IdEjecutor(usuario)));
        });
    }

    private static int IdEjecutor(ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst("sub")?.Value, out var idUsuario) ? idUsuario : 0;
}