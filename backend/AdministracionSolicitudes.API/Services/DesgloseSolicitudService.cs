using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;
using MySqlConnector;

namespace AdministracionSolicitudes.API.Services;

public sealed class DesgloseSolicitudService : IDesgloseSolicitudService
{
    public const int TamanoPagina = 10;

    private const string Modulo = "Desgloses de solicitudes";
    private const string MensajeDuplicado = "Ya existe un desglose para el mes y año seleccionados.";
    private const string MensajeNoExiste = "El desglose no existe.";
    private const string MensajeSolicitudNoExiste = "La solicitud no existe.";
    private const string MensajeSolicitudAprobada = "La solicitud ya tiene una propuesta aprobada; sus desgloses no se pueden modificar.";
    private const string MensajeRelacionado = "No se puede eliminar un registro con datos relacionados.";

    // Límites de las columnas de desglosesolicitud: horas decimal(5,2), monto/total decimal(10,2),
    // observaciones varchar(500). El monto máximo garantiza que monto + IVA quepa en decimal(10,2).
    private const decimal HorasMaximas = 999.99m;
    private const decimal MontoMaximo = 88495575.21m;
    private const int ObservacionesMaximas = 500;

    private readonly IDesgloseSolicitudRepository _repository;
    private readonly IBitacoraService _bitacora;

    public DesgloseSolicitudService(IDesgloseSolicitudRepository repository, IBitacoraService bitacora)
    {
        _repository = repository;
        _bitacora = bitacora;
    }

    public async Task<PagedResult<DesgloseSolicitud>?> ObtenerPaginaAsync(int idSolicitud, int pagina, int usuarioId)
    {
        try
        {
            if (!await _repository.SolicitudExisteAsync(idSolicitud)) return null;
            var resultado = await _repository.ObtenerPaginaAsync(idSolicitud, pagina, TamanoPagina);
            await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, "desgloses de la solicitud");
            return resultado;
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<DesgloseSolicitud?> ObtenerPorIdAsync(int idSolicitud, int mes, int anio, int usuarioId)
    {
        try
        {
            var resultado = await _repository.ObtenerPorIdAsync(idSolicitud, mes, anio);
            if (resultado is not null)
                await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, "desglose de la solicitud");
            return resultado;
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<DesgloseOperacionResultado> CrearAsync(int idSolicitud, DesgloseSolicitudEntrada entrada, int usuarioId)
    {
        var validacion = Validar(entrada);
        if (validacion is not null) return validacion;
        try
        {
            if (!await _repository.SolicitudExisteAsync(idSolicitud))
                return new(DesgloseOperacionEstado.SolicitudNoEncontrada, MensajeSolicitudNoExiste);
            if (await _repository.SolicitudTieneParticipacionAprobadaAsync(idSolicitud))
                return new(DesgloseOperacionEstado.SolicitudAprobada, MensajeSolicitudAprobada);
            if (await _repository.ExisteAsync(idSolicitud, entrada.Mes!.Value, entrada.Anio!.Value))
                return new(DesgloseOperacionEstado.Duplicado, MensajeDuplicado);

            var desglose = Construir(idSolicitud, entrada);
            await _repository.CrearAsync(desglose);
            await _bitacora.RegistrarCreacionAsync(usuarioId, Modulo, desglose);
            return new(DesgloseOperacionEstado.Exito, "Desglose creado correctamente.", desglose);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            return new(DesgloseOperacionEstado.Duplicado, MensajeDuplicado);
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<DesgloseOperacionResultado> ActualizarAsync(int idSolicitud, int mesOriginal, int anioOriginal, DesgloseSolicitudEntrada entrada, int usuarioId)
    {
        var validacion = Validar(entrada);
        if (validacion is not null) return validacion;
        try
        {
            if (await _repository.SolicitudTieneParticipacionAprobadaAsync(idSolicitud))
                return new(DesgloseOperacionEstado.SolicitudAprobada, MensajeSolicitudAprobada);
            var anterior = await _repository.ObtenerPorIdAsync(idSolicitud, mesOriginal, anioOriginal);
            if (anterior is null) return new(DesgloseOperacionEstado.NoEncontrado, MensajeNoExiste);
            if (await _repository.ExisteAsync(idSolicitud, entrada.Mes!.Value, entrada.Anio!.Value, mesOriginal, anioOriginal))
                return new(DesgloseOperacionEstado.Duplicado, MensajeDuplicado);

            var actual = Construir(idSolicitud, entrada);
            if (!await _repository.ActualizarAsync(actual, mesOriginal, anioOriginal))
                return new(DesgloseOperacionEstado.NoEncontrado, MensajeNoExiste);
            await _bitacora.RegistrarActualizacionAsync(usuarioId, Modulo, anterior, actual);
            return new(DesgloseOperacionEstado.Exito, "Desglose actualizado correctamente.", actual);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            return new(DesgloseOperacionEstado.Duplicado, MensajeDuplicado);
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<DesgloseOperacionResultado> EliminarAsync(int idSolicitud, int mes, int anio, int usuarioId)
    {
        try
        {
            if (await _repository.SolicitudTieneParticipacionAprobadaAsync(idSolicitud))
                return new(DesgloseOperacionEstado.SolicitudAprobada, MensajeSolicitudAprobada);
            var existente = await _repository.ObtenerPorIdAsync(idSolicitud, mes, anio);
            if (existente is null) return new(DesgloseOperacionEstado.NoEncontrado, MensajeNoExiste);
            if (!await _repository.EliminarAsync(idSolicitud, mes, anio))
                return new(DesgloseOperacionEstado.NoEncontrado, MensajeNoExiste);
            await _bitacora.RegistrarEliminacionAsync(usuarioId, Modulo, existente);
            return new(DesgloseOperacionEstado.Exito, "Desglose eliminado correctamente.");
        }
        catch (MySqlException exception) when (exception.Number == 1451)
        {
            return new(DesgloseOperacionEstado.DatosRelacionados, MensajeRelacionado);
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    private static DesgloseOperacionResultado? Validar(DesgloseSolicitudEntrada? entrada)
    {
        if (entrada is null)
            return new(DesgloseOperacionEstado.Validacion, "Debe indicar los datos del desglose.");

        var errores = new Dictionary<string, string[]>();
        if (entrada.Mes is null) errores["mes"] = ["El mes es requerido."];
        else if (entrada.Mes is < 1 or > 12) errores["mes"] = ["El mes debe estar entre 1 y 12."];
        if (entrada.Anio is null) errores["anio"] = ["El año es requerido."];
        else if (entrada.Anio is < 1 or > 9999) errores["anio"] = ["El año debe estar entre 1 y 9999."];
        if (entrada.Horas is null) errores["horas"] = ["Las horas son requeridas."];
        else if (entrada.Horas < 0 || entrada.Horas > HorasMaximas || TieneMasDeDosDecimales(entrada.Horas.Value))
            errores["horas"] = ["Las horas deben estar entre 0 y 999.99, con máximo dos decimales."];
        if (entrada.Monto is null) errores["monto"] = ["El monto es requerido."];
        else if (entrada.Monto < 0 || entrada.Monto > MontoMaximo || TieneMasDeDosDecimales(entrada.Monto.Value))
            errores["monto"] = ["El monto debe estar entre 0 y 88495575.21, con máximo dos decimales."];
        if (entrada.PorcentajeCobro is null) errores["porcentajeCobro"] = ["El porcentaje de cobro es requerido."];
        else if (entrada.PorcentajeCobro < 0 || entrada.PorcentajeCobro > 100 || TieneMasDeDosDecimales(entrada.PorcentajeCobro.Value))
            errores["porcentajeCobro"] = ["El porcentaje de cobro debe estar entre 0 y 100, con máximo dos decimales."];
        if (entrada.Observaciones?.Trim().Length > ObservacionesMaximas)
            errores["observaciones"] = ["Las observaciones no pueden superar los 500 caracteres."];
        return errores.Count == 0 ? null : new(DesgloseOperacionEstado.Validacion, "Revise los datos ingresados.", Errores: errores);
    }

    private static bool TieneMasDeDosDecimales(decimal valor) => decimal.Round(valor, 2) != valor;

    private static DesgloseSolicitud Construir(int idSolicitud, DesgloseSolicitudEntrada entrada)
    {
        var monto = entrada.Monto!.Value;
        var iva = Math.Round(monto * 0.13m, 2, MidpointRounding.AwayFromZero);
        return new DesgloseSolicitud
        {
            IdSolicitud = idSolicitud,
            Mes = entrada.Mes!.Value,
            Anio = entrada.Anio!.Value,
            Horas = entrada.Horas!.Value,
            Monto = monto,
            Iva = iva,
            Total = monto + iva,
            Observaciones = string.IsNullOrWhiteSpace(entrada.Observaciones) ? null : entrada.Observaciones.Trim(),
            PorcentajeCobro = entrada.PorcentajeCobro!.Value
        };
    }
}
