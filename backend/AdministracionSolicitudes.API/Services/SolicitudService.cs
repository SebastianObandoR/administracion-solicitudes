using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;

namespace AdministracionSolicitudes.API.Services;

public sealed class SolicitudService : ISolicitudService
{
    private readonly ISolicitudRepository _solicitudRepository;

    public SolicitudService(ISolicitudRepository solicitudRepository)
    {
        _solicitudRepository = solicitudRepository;
    }

    public async Task<PagedResult<Solicitud>> ObtenerPaginaAsync(int pagina, int idUsuarioEjecutor)
    {
        var resultado = await _solicitudRepository.ObtenerPaginaAsync(pagina, idUsuarioEjecutor);
        var feriados = await _solicitudRepository.ObtenerFeriadosAsync();
        foreach (var solicitud in resultado.Items)
            solicitud.Semaforo = SemaforoSolicitud.Evaluar(solicitud, feriados, SemaforoSolicitud.FechaActual);
        return resultado;
    }

    public async Task<Solicitud?> ObtenerPorIdAsync(int idSolicitud, int idUsuarioEjecutor)
    {
        var solicitud = await _solicitudRepository.ObtenerPorIdAsync(idSolicitud, idUsuarioEjecutor);
        if (solicitud is not null)
        {
            var feriados = await _solicitudRepository.ObtenerFeriadosAsync();
            solicitud.Semaforo = SemaforoSolicitud.Evaluar(solicitud, feriados, SemaforoSolicitud.FechaActual);
        }
        return solicitud;
    }

    public Task<SolicitudOpciones> ObtenerOpcionesAsync(int idUsuarioEjecutor)
        => _solicitudRepository.ObtenerOpcionesAsync(idUsuarioEjecutor);

    public async Task<SolicitudOperacionResultado> CrearAsync(SolicitudEntrada entrada, int idUsuarioEjecutor)
    {
        var errores = SolicitudValidacion.Validar(entrada, esEdicion: false);
        if (errores.Count > 0)
            return new(SolicitudOperacionEstado.Validacion, "Revise los datos ingresados.", Errores: errores);
        return Convertir(await _solicitudRepository.CrearAsync(entrada, idUsuarioEjecutor), "Solicitud creada correctamente.");
    }

    public async Task<SolicitudOperacionResultado> ActualizarAsync(int idSolicitud, SolicitudEntrada entrada, int idUsuarioEjecutor)
    {
        var errores = SolicitudValidacion.Validar(entrada, esEdicion: true);
        if (errores.Count > 0)
            return new(SolicitudOperacionEstado.Validacion, "Revise los datos ingresados.", Errores: errores);
        return Convertir(await _solicitudRepository.ActualizarAsync(idSolicitud, entrada, idUsuarioEjecutor), "Solicitud actualizada correctamente.");
    }

    public async Task<SolicitudOperacionResultado> EliminarAsync(int idSolicitud, int idUsuarioEjecutor)
        => Convertir(await _solicitudRepository.EliminarAsync(idSolicitud, idUsuarioEjecutor), "Solicitud eliminada correctamente.");

    private static SolicitudOperacionResultado Convertir(SolicitudPersistenciaResultado resultado, string mensajeExito)
    {
        var mensaje = resultado.Estado switch
        {
            SolicitudOperacionEstado.Exito => mensajeExito,
            SolicitudOperacionEstado.NoEncontrada => "La solicitud no existe.",
            SolicitudOperacionEstado.ConsecutivoDuplicado => "Ya existe una solicitud con ese consecutivo de oficio.",
            SolicitudOperacionEstado.DatosRelacionados => "No se puede eliminar un registro con datos relacionados.",
            SolicitudOperacionEstado.ReferenciaInvalida => "El representante o el estado seleccionado no existe.",
            _ => throw new InvalidOperationException("Resultado de solicitud no reconocido.")
        };
        return new(resultado.Estado, mensaje, resultado.Solicitud);
    }
}
