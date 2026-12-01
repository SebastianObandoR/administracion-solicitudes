using System.Security.Claims;
using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;
using AdministracionSolicitudes.API.Services;

namespace AdministracionSolicitudes.API;

public static class DesgloseSolicitudEndpoint
{
    public static void MapDesgloseSolicitudEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/solicitudes/{idSolicitud:int}/desgloses")
            .WithTags("SOL2 - Desgloses de solicitudes")
            .RequireAuthorization();

        group.AddEndpointFilter(async (context, next) =>
        {
            var idUsuario = IdEjecutor(context.HttpContext.User);
            var usuarios = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            if (idUsuario <= 0 || !await usuarios.EsUsuarioActivoAsync(idUsuario))
                return Results.Json(new { mensaje = "Por favor inicie sesión para utilizar el sistema" }, statusCode: 401);
            return await next(context);
        });

        group.MapGet("/page", async (int idSolicitud, ClaimsPrincipal usuario, IDesgloseSolicitudService service,
            int pageNumber = 1, int pageSize = DesgloseSolicitudService.TamanoPagina) =>
        {
            if (idSolicitud <= 0) return SolicitudInvalida();
            if (pageNumber < 1 || pageSize != DesgloseSolicitudService.TamanoPagina)
                return Results.BadRequest(new { mensaje = "Indique una página mayor que cero. El listado muestra diez desgloses por página." });
            var pagina = await service.ObtenerPaginaAsync(idSolicitud, pageNumber, IdEjecutor(usuario));
            return pagina is null ? Results.NotFound(new { mensaje = "La solicitud no existe." }) : Results.Ok(pagina);
        });

        group.MapGet("/{mes:int}/{anio:int}", async (int idSolicitud, int mes, int anio, ClaimsPrincipal usuario, IDesgloseSolicitudService service) =>
        {
            if (idSolicitud <= 0 || mes is < 1 or > 12 || anio is < 1 or > 9999) return DesgloseInvalido();
            var desglose = await service.ObtenerPorIdAsync(idSolicitud, mes, anio, IdEjecutor(usuario));
            return desglose is null ? Results.NotFound(new { mensaje = "El desglose no existe." }) : Results.Ok(desglose);
        });

        group.MapPost("", async (int idSolicitud, DesgloseSolicitudEntrada entrada, ClaimsPrincipal usuario, IDesgloseSolicitudService service) =>
        {
            if (idSolicitud <= 0) return SolicitudInvalida();
            var resultado = await service.CrearAsync(idSolicitud, entrada, IdEjecutor(usuario));
            return resultado.Estado == DesgloseOperacionEstado.Exito
                ? Results.Created($"/api/solicitudes/{idSolicitud}/desgloses/{resultado.Desglose!.Mes}/{resultado.Desglose.Anio}",
                    new { mensaje = resultado.Mensaje, desglose = resultado.Desglose })
                : Responder(resultado);
        });

        group.MapPut("/{mesOriginal:int}/{anioOriginal:int}", async (int idSolicitud, int mesOriginal, int anioOriginal,
            DesgloseSolicitudEntrada entrada, ClaimsPrincipal usuario, IDesgloseSolicitudService service) =>
        {
            if (idSolicitud <= 0 || mesOriginal is < 1 or > 12 || anioOriginal is < 1 or > 9999) return DesgloseInvalido();
            return Responder(await service.ActualizarAsync(idSolicitud, mesOriginal, anioOriginal, entrada, IdEjecutor(usuario)));
        });

        group.MapDelete("/{mes:int}/{anio:int}", async (int idSolicitud, int mes, int anio, ClaimsPrincipal usuario, IDesgloseSolicitudService service) =>
        {
            if (idSolicitud <= 0 || mes is < 1 or > 12 || anio is < 1 or > 9999) return DesgloseInvalido();
            return Responder(await service.EliminarAsync(idSolicitud, mes, anio, IdEjecutor(usuario)));
        });
    }

    private static int IdEjecutor(ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst("sub")?.Value, out var idUsuario) ? idUsuario : 0;

    private static IResult SolicitudInvalida()
        => Results.BadRequest(new { mensaje = "Identificador de solicitud inválido." });

    private static IResult DesgloseInvalido()
        => Results.BadRequest(new { mensaje = "Los datos que identifican el desglose no son válidos." });

    private static IResult Responder(DesgloseOperacionResultado resultado)
    {
        var respuesta = new { mensaje = resultado.Mensaje, desglose = resultado.Desglose, errores = resultado.Errores };
        return resultado.Estado switch
        {
            DesgloseOperacionEstado.Exito => Results.Ok(respuesta),
            DesgloseOperacionEstado.Validacion => Results.BadRequest(respuesta),
            DesgloseOperacionEstado.NoEncontrado or DesgloseOperacionEstado.SolicitudNoEncontrada => Results.NotFound(respuesta),
            DesgloseOperacionEstado.Duplicado or DesgloseOperacionEstado.DatosRelacionados
                or DesgloseOperacionEstado.SolicitudAprobada => Results.Conflict(respuesta),
            _ => throw new InvalidOperationException("Resultado de operación no reconocido.")
        };
    }
}
