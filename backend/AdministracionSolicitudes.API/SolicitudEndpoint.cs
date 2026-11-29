using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;
using AdministracionSolicitudes.API.Services;
using System.Security.Claims;

namespace AdministracionSolicitudes.API;

public static class SolicitudEndpoint
{
    public static void MapSolicitudEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/solicitudes").WithTags("Solicitudes").RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            var idUsuario = IdEjecutor(context.HttpContext.User);
            var usuarios = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            if (idUsuario <= 0 || !await usuarios.EsUsuarioActivoAsync(idUsuario))
                return Results.Json(new { mensaje = "Por favor inicie sesión para utilizar el sistema" }, statusCode: 401);
            return await next(context);
        });

        group.MapGet("/page", async (ClaimsPrincipal usuario, ISolicitudService service,
            int pageNumber = 1, int pageSize = 5) =>
        {
            if (pageNumber < 1 || pageSize != 5)
                return Results.BadRequest(new { mensaje = "Indique una página mayor que cero. El listado muestra cinco solicitudes por página." });
            return Results.Ok(await service.ObtenerPaginaAsync(pageNumber, IdEjecutor(usuario)));
        });

        group.MapGet("/opciones", async (ClaimsPrincipal usuario, ISolicitudService service)
            => Results.Ok(await service.ObtenerOpcionesAsync(IdEjecutor(usuario))));

        group.MapGet("/{id:int}", async (int id, ClaimsPrincipal usuario, ISolicitudService service) =>
        {
            if (id <= 0) return IdInvalido();
            var solicitud = await service.ObtenerPorIdAsync(id, IdEjecutor(usuario));
            return solicitud is null ? Results.NotFound(new { mensaje = "La solicitud no existe." }) : Results.Ok(solicitud);
        });

        group.MapPost("", async (SolicitudEntrada entrada, ClaimsPrincipal usuario, ISolicitudService service) =>
        {
            var resultado = await service.CrearAsync(entrada, IdEjecutor(usuario));
            return resultado.Estado == SolicitudOperacionEstado.Exito
                ? Results.Created($"/api/solicitudes/{resultado.Solicitud!.IdSolicitud}",
                    new { mensaje = resultado.Mensaje, solicitud = resultado.Solicitud })
                : Responder(resultado);
        });

        group.MapPut("/{id:int}", async (int id, SolicitudEntrada entrada, ClaimsPrincipal usuario, ISolicitudService service) =>
        {
            if (id <= 0) return IdInvalido();
            return Responder(await service.ActualizarAsync(id, entrada, IdEjecutor(usuario)));
        });

        group.MapDelete("/{id:int}", async (int id, ClaimsPrincipal usuario, ISolicitudService service) =>
        {
            if (id <= 0) return IdInvalido();
            return Responder(await service.EliminarAsync(id, IdEjecutor(usuario)));
        });
    }

    private static int IdEjecutor(ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst("sub")?.Value, out var idUsuario) ? idUsuario : 0;

    private static IResult IdInvalido()
        => Results.BadRequest(new { mensaje = "Identificador de solicitud inválido." });

    private static IResult Responder(SolicitudOperacionResultado resultado)
    {
        var respuesta = new { mensaje = resultado.Mensaje, solicitud = resultado.Solicitud, errores = resultado.Errores };
        return resultado.Estado switch
        {
            SolicitudOperacionEstado.Exito => Results.Ok(respuesta),
            SolicitudOperacionEstado.Validacion or SolicitudOperacionEstado.ReferenciaInvalida => Results.BadRequest(respuesta),
            SolicitudOperacionEstado.NoEncontrada => Results.NotFound(respuesta),
            SolicitudOperacionEstado.ConsecutivoDuplicado or SolicitudOperacionEstado.DatosRelacionados => Results.Conflict(respuesta),
            _ => throw new InvalidOperationException("Resultado de operación no reconocido.")
        };
    }
}
