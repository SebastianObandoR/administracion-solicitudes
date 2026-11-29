using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Services;
using System.Security.Claims;

namespace AdministracionSolicitudes.API;

public static class UsuarioEndpoint
{
    public static void MapUsuarioEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/usuarios").WithTags("Usuarios").RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            var idUsuarioEjecutor = ObtenerIdUsuario(context.HttpContext.User);
            var usuarioService = context.HttpContext.RequestServices.GetRequiredService<IUsuarioService>();
            if (idUsuarioEjecutor <= 0 || !await usuarioService.EsUsuarioActivoAsync(idUsuarioEjecutor))
                return Results.Json(new { mensaje = "Por favor inicie sesión para utilizar el sistema" }, statusCode: 401);
            return await next(context);
        });

        group.MapGet("/page", async (ClaimsPrincipal usuario, IUsuarioService service,
            int pageNumber = 1, int pageSize = 10) =>
        {
            if (pageNumber < 1 || pageSize is < 1 or > 10)
                return Results.BadRequest(new { mensaje = "Indique una página mayor que cero y entre 1 y 10 registros por página." });
            return Results.Ok(await service.ObtenerPaginaAsync(pageNumber, pageSize, ObtenerIdUsuario(usuario)));
        });

        group.MapGet("/{id:int}", async (int id, ClaimsPrincipal usuario, IUsuarioService service) =>
        {
            if (id <= 0) return IdInvalido();
            var encontrado = await service.ObtenerPorIdAsync(id, ObtenerIdUsuario(usuario));
            return encontrado is null
                ? Results.NotFound(new { mensaje = "Usuario no encontrado." })
                : Results.Ok(encontrado);
        });

        group.MapPost("", async (UsuarioEntrada entrada, ClaimsPrincipal usuario, IUsuarioService service) =>
        {
            var resultado = await service.CrearAsync(entrada, ObtenerIdUsuario(usuario));
            if (resultado.Estado == UsuarioOperacionEstado.Exito)
                return Results.Created($"/api/usuarios/{resultado.Usuario!.IdUsuario}",
                    new { mensaje = resultado.Mensaje, usuario = resultado.Usuario });
            return Responder(resultado);
        });

        group.MapPut("/{id:int}", async (int id, UsuarioEntrada entrada, ClaimsPrincipal usuario, IUsuarioService service) =>
        {
            if (id <= 0) return IdInvalido();
            return Responder(await service.ActualizarAsync(id, entrada, ObtenerIdUsuario(usuario)));
        });

        group.MapPatch("/{id:int}/estado", async (int id, UsuarioEstadoEntrada entrada,
            ClaimsPrincipal usuario, IUsuarioService service) =>
        {
            if (id <= 0) return IdInvalido();
            return Responder(await service.CambiarEstadoAsync(id, entrada, ObtenerIdUsuario(usuario)));
        });

        group.MapDelete("/{id:int}", async (int id, ClaimsPrincipal usuario, IUsuarioService service) =>
        {
            if (id <= 0) return IdInvalido();
            return Responder(await service.EliminarAsync(id, ObtenerIdUsuario(usuario)));
        });
    }

    private static int ObtenerIdUsuario(ClaimsPrincipal usuario)
        => int.TryParse(usuario.FindFirst("sub")?.Value, out var idUsuario) ? idUsuario : 0;

    private static IResult IdInvalido() => Results.BadRequest(new { mensaje = "Identificador de usuario inválido." });

    private static IResult Responder(UsuarioOperacionResultado resultado)
    {
        var respuesta = new { mensaje = resultado.Mensaje, usuario = resultado.Usuario };
        return resultado.Estado switch
        {
            UsuarioOperacionEstado.Exito => Results.Ok(respuesta),
            UsuarioOperacionEstado.Validacion => Results.BadRequest(respuesta),
            UsuarioOperacionEstado.NoEncontrado => Results.NotFound(respuesta),
            UsuarioOperacionEstado.Duplicado or UsuarioOperacionEstado.DatosRelacionados => Results.Conflict(respuesta),
            _ => throw new InvalidOperationException("Resultado de operación no reconocido.")
        };
    }
}
