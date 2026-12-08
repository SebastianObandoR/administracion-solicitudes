using System.Security.Claims;
using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;
using AdministracionSolicitudes.API.Services;

namespace AdministracionSolicitudes.API;

public static class TareaEndpoint
{
    public static void MapTareaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/solicitudes/{idSolicitud:int}/tareas")
            .WithTags("TAR1 - Tareas de solicitudes")
            .RequireAuthorization();

        group.AddEndpointFilter(async (context, next) =>
        {
            var idUsuario = IdEjecutor(context.HttpContext.User);
            var usuarios = context.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            if (idUsuario <= 0 || !await usuarios.EsUsuarioActivoAsync(idUsuario))
                return Results.Json(new { mensaje = "Por favor inicie sesión para utilizar el sistema" }, statusCode: 401);
            return await next(context);
        });

        group.MapGet("/page", async (int idSolicitud, ClaimsPrincipal usuario, ITareaService service,
            int pageNumber = 1, int pageSize = TareaService.TamanoPagina) =>
        {
            if (idSolicitud <= 0) return SolicitudInvalida();
            if (pageNumber < 1 || pageSize != TareaService.TamanoPagina)
                return Results.BadRequest(new { mensaje = "Indique una pagina mayor que cero y diez tareas por pagina" });
            var pagina = await service.ObtenerPaginaAsync(idSolicitud, pageNumber, IdEjecutor(usuario));
            return pagina is null ? Results.NotFound(new { mensaje = "La solicitud no existe" }) : Results.Ok(pagina);
        });

        group.MapGet("/opciones", async (int idSolicitud, ClaimsPrincipal usuario, ITareaService service) =>
        {
            if (idSolicitud <= 0) return SolicitudInvalida();
            var opciones = await service.ObtenerOpcionesAsync(idSolicitud, IdEjecutor(usuario));
            return opciones is null ? Results.NotFound(new { mensaje = "La solicitud no existe" }) : Results.Ok(opciones);
        });

        group.MapGet("/{idTarea:int}", async (int idSolicitud, int idTarea, ClaimsPrincipal usuario, ITareaService service) =>
        {
            if (idSolicitud <= 0 || idTarea <= 0) return TareaInvalida();
            var tarea = await service.ObtenerPorIdAsync(idSolicitud, idTarea, IdEjecutor(usuario));
            return tarea is null ? Results.NotFound(new { mensaje = "La tarea no existe" }) : Results.Ok(tarea);
        });

        group.MapPost("", async (int idSolicitud, TareaEntrada entrada, ClaimsPrincipal usuario, ITareaService service) =>
        {
            if (idSolicitud <= 0) return SolicitudInvalida();
            var resultado = await service.CrearAsync(idSolicitud, entrada, IdEjecutor(usuario));
            return resultado.Estado == TareaOperacionEstado.Exito
                ? Results.Created($"/api/solicitudes/{idSolicitud}/tareas/{resultado.Tarea!.IdTarea}",
                    new { mensaje = resultado.Mensaje, tarea = resultado.Tarea })
                : Responder(resultado);
        });

        group.MapPut("/{idTarea:int}", async (int idSolicitud, int idTarea, TareaEntrada entrada,
            ClaimsPrincipal usuario, ITareaService service) =>
        {
            if (idSolicitud <= 0 || idTarea <= 0) return TareaInvalida();
            return Responder(await service.ActualizarAsync(idSolicitud, idTarea, entrada, IdEjecutor(usuario)));
        });

        group.MapDelete("/{idTarea:int}", async (int idSolicitud, int idTarea, ClaimsPrincipal usuario, ITareaService service) =>
        {
            if (idSolicitud <= 0 || idTarea <= 0) return TareaInvalida();
            return Responder(await service.EliminarAsync(idSolicitud, idTarea, IdEjecutor(usuario)));
        });
    }

    private static int IdEjecutor(ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst("sub")?.Value, out var idUsuario) ? idUsuario : 0;

    private static IResult SolicitudInvalida()
        => Results.BadRequest(new { mensaje = "Identificador de solicitud invalido" });

    private static IResult TareaInvalida()
        => Results.BadRequest(new { mensaje = "Los datos que identifican la tarea no son validos" });

    private static IResult Responder(TareaOperacionResultado resultado)
    {
        var respuesta = new { mensaje = resultado.Mensaje, tarea = resultado.Tarea, errores = resultado.Errores };
        return resultado.Estado switch
        {
            TareaOperacionEstado.Exito => Results.Ok(respuesta),
            TareaOperacionEstado.Validacion => Results.BadRequest(respuesta),
            TareaOperacionEstado.NoEncontrado or TareaOperacionEstado.SolicitudNoEncontrada => Results.NotFound(respuesta),
            TareaOperacionEstado.DatosRelacionados => Results.Conflict(respuesta),
            _ => throw new InvalidOperationException("Resultado de operacion no reconocido")
        };
    }
}