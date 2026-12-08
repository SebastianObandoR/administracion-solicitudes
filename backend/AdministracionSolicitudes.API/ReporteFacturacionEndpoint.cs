using System.Security.Claims;
using AdministracionSolicitudes.API.Repository;
using AdministracionSolicitudes.API.Services;

namespace AdministracionSolicitudes.API;

public static class ReporteFacturacionEndpoint
{
    public static void MapReporteFacturacionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reportes")
            .WithTags("SOL7 - Reporte de facturación mensual")
            .RequireAuthorization();

        group.AddEndpointFilter(async (context, next) =>
        {
            var idUsuario = IdEjecutor(context.HttpContext.User);
            var usuarios = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            if (idUsuario <= 0 || !await usuarios.EsUsuarioActivoAsync(idUsuario))
                return Results.Json(new { mensaje = "Por favor inicie sesión para utilizar el sistema" }, statusCode: 401);
            return await next(context);
        });

        group.MapGet("/facturacion-mensual", async (int? mes, int? anio, ClaimsPrincipal usuario, IReporteFacturacionService service) =>
        {
            if (mes is null or < 1 or > 12 || anio is null or < 1 or > 9999)
                return Results.BadRequest(new { mensaje = "Debe indicar un mes entre 1 y 12 y un año válido." });
            return Results.Ok(await service.ObtenerMensualAsync(mes.Value, anio.Value, IdEjecutor(usuario)));
        });
    }

    private static int IdEjecutor(ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst("sub")?.Value, out var idUsuario) ? idUsuario : 0;
}
