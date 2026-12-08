using AdministracionSolicitudes.API.Repository;
using System.Data.Common;
using System.Text.Json;

namespace AdministracionSolicitudes.API;

public sealed class UsuarioErrorMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<UsuarioErrorMiddleware> _logger;

    public UsuarioErrorMiddleware(RequestDelegate next, ILogger<UsuarioErrorMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api/usuarios"))
        {
            await _next(context);
            return;
        }
        try
        {
            await _next(context);

            if (context.Response.StatusCode == StatusCodes.Status400BadRequest
                && !context.Response.HasStarted)
            {
                await context.Response.WriteAsJsonAsync(new
                {
                    mensaje = "La solicitud no tiene un formato válido. Revise los datos enviados e intente de nuevo."
                });
            }
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            if (exception is BadHttpRequestException or JsonException)
            {
                var estado = exception is BadHttpRequestException solicitudInvalida
                    ? solicitudInvalida.StatusCode : StatusCodes.Status400BadRequest;
                context.Response.Clear();
                context.Response.StatusCode = estado;
                await context.Response.WriteAsJsonAsync(new { mensaje = "La solicitud no tiene un formato válido. Revise los datos enviados e intente de nuevo." });
                return;
            }

            var detalleTecnico = exception is DbException errorDatos
                ? $"USR4: {exception.GetType().Name}; código {errorDatos.ErrorCode}."
                : $"USR4: {exception.GetType().Name}.";
            _logger.LogError("{DetalleTecnico} Referencia {Referencia}", detalleTecnico, context.TraceIdentifier);

            if (int.TryParse(context.User.FindFirst("sub")?.Value, out var idUsuarioEjecutor) && idUsuarioEjecutor > 0)
            {
                try
                {
                    var bitacora = context.RequestServices.GetRequiredService<IBitacoraRepository>();
                    await bitacora.RegistrarErrorAsync(idUsuarioEjecutor, "Usuarios", detalleTecnico);
                }
                catch
                {
                    _logger.LogError("No se pudo registrar el error técnico de USR4 en la base de datos. Referencia {Referencia}", context.TraceIdentifier);
                }
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                mensaje = "Ocurrió un error al procesar la operación de usuarios. Intente nuevamente.",
                referencia = context.TraceIdentifier
            });
        }
    }
}
