using System.Security.Claims;
using AdministracionSolicitudes.API.Repository;
using AdministracionSolicitudes.API.Services;

namespace AdministracionSolicitudes.API;

public static class ReporteTareasSolicitudEndpoint
{
    public static void MapReporteTareasSolicitudEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reportes/tareas-por-solicitud")
            .WithTags("TAR3 - Reporte de tareas por solicitud")
            .RequireAuthorization();

        group.AddEndpointFilter(async (context, next) =>
        {
            var idUsuario = IdEjecutor(context.HttpContext.User);
            var usuarios = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            if (idUsuario <= 0 || !await usuarios.EsUsuarioActivoAsync(idUsuario))
                return Results.Json(new { mensaje = "Por favor inicie sesion para utilizar el sistema" }, statusCode: 401);
            return await next(context);
        });

        group.MapGet("/solicitudes", async (ClaimsPrincipal usuario, IReporteTareasSolicitudService service)
            => Results.Ok(await service.ObtenerSolicitudesAsync(IdEjecutor(usuario))));

        group.MapGet("", async (int? idSolicitud, int? mes, int? anio, ClaimsPrincipal usuario, IReporteTareasSolicitudService service) =>
        {
            if (idSolicitud is null or <= 0 || mes is null or < 1 or > 12 || anio is null or < 2000 or > 2100)
                return Results.BadRequest(new { mensaje = "Debe indicar una solicitud un mes entre 1 y 12 y un anio entre 2000 y 2100" });
            return Results.Ok(await service.ObtenerReporteAsync(idSolicitud.Value, mes.Value, anio.Value, IdEjecutor(usuario)));
        });
    }

    private static int IdEjecutor(ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst("sub")?.Value, out var idUsuario) ? idUsuario : 0;
}