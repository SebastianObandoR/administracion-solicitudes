using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Repository;
using MySqlConnector;

namespace AdministracionSolicitudes.API.Services;

public sealed class TareaService : ITareaService
{
    public const int TamanoPagina = 10;

    private const string Modulo = "Tareas";
    private const string MensajeNoExiste = "La tarea no existe";
    private const string MensajeSolicitudNoExiste = "La solicitud no existe";
    private const string MensajeUsuarioNoExiste = "El usuario seleccionado no existe";
    private const string MensajeRelacionado = "No se puede eliminar un registro con datos relacionados.";
    private const int DescripcionMaxima = 500;
    private const decimal HorasMinimas = 0.01m;
    private const decimal HorasMaximas = 999.99m;

    private readonly ITareaRepository _repository;
    private readonly IBitacoraService _bitacora;

    public TareaService(ITareaRepository repository, IBitacoraService bitacora)
    {
        _repository = repository;
        _bitacora = bitacora;
    }

    public async Task<PagedResult<Tarea>?> ObtenerPaginaAsync(int idSolicitud, int pagina, int usuarioId)
    {
        try
        {
            if (!await _repository.SolicitudExisteAsync(idSolicitud)) return null;
            var resultado = await _repository.ObtenerPaginaAsync(idSolicitud, pagina, TamanoPagina);
            await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, Modulo);
            return resultado;
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<TareaOpciones?> ObtenerOpcionesAsync(int idSolicitud, int usuarioId)
    {
        try
        {
            if (!await _repository.SolicitudExisteAsync(idSolicitud)) return null;
            var usuarios = await _repository.ObtenerUsuariosAsync();
            await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, "usuarios");
            return new TareaOpciones
            {
                Usuarios = usuarios,
                FechaActual = DateOnly.FromDateTime(SemaforoSolicitud.FechaActual)
            };
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<Tarea?> ObtenerPorIdAsync(int idSolicitud, int idTarea, int usuarioId)
    {
        try
        {
            var resultado = await _repository.ObtenerPorIdAsync(idSolicitud, idTarea);
            if (resultado is not null)
                await _bitacora.RegistrarConsultaAsync(usuarioId, Modulo, "tarea de la solicitud");
            return resultado;
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<TareaOperacionResultado> CrearAsync(int idSolicitud, TareaEntrada entrada, int usuarioId)
    {
        var validacion = Validar(entrada, null);
        if (validacion is not null) return validacion;
        try
        {
            if (!await _repository.SolicitudExisteAsync(idSolicitud))
                return new(TareaOperacionEstado.SolicitudNoEncontrada, MensajeSolicitudNoExiste);
            if (!await _repository.UsuarioExisteAsync(entrada.IdUsuario!.Value))
                return UsuarioInvalido();

            var tarea = Construir(idSolicitud, 0, entrada);
            tarea.IdTarea = await _repository.CrearAsync(tarea);
            var creada = await _repository.ObtenerPorIdAsync(idSolicitud, tarea.IdTarea) ?? tarea;
            await _bitacora.RegistrarCreacionAsync(usuarioId, Modulo, creada);
            return new(TareaOperacionEstado.Exito, "Tarea creada correctamente", creada);
        }
        catch (MySqlException exception) when (exception.Number == 1452)
        {
            return UsuarioInvalido();
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<TareaOperacionResultado> ActualizarAsync(int idSolicitud, int idTarea, TareaEntrada entrada, int usuarioId)
    {
        try
        {
            var anterior = await _repository.ObtenerPorIdAsync(idSolicitud, idTarea);
            if (anterior is null) return new(TareaOperacionEstado.NoEncontrado, MensajeNoExiste);

            var validacion = Validar(entrada, anterior.Fecha);
            if (validacion is not null) return validacion;
            if (!await _repository.UsuarioExisteAsync(entrada.IdUsuario!.Value))
                return UsuarioInvalido();

            var tarea = Construir(idSolicitud, idTarea, entrada);
            if (!await _repository.ActualizarAsync(tarea))
                return new(TareaOperacionEstado.NoEncontrado, MensajeNoExiste);
            var actual = await _repository.ObtenerPorIdAsync(idSolicitud, idTarea) ?? tarea;
            await _bitacora.RegistrarActualizacionAsync(usuarioId, Modulo, anterior, actual);
            return new(TareaOperacionEstado.Exito, "Tarea actualizada correctamente", actual);
        }
        catch (MySqlException exception) when (exception.Number == 1452)
        {
            return UsuarioInvalido();
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    public async Task<TareaOperacionResultado> EliminarAsync(int idSolicitud, int idTarea, int usuarioId)
    {
        try
        {
            var existente = await _repository.ObtenerPorIdAsync(idSolicitud, idTarea);
            if (existente is null) return new(TareaOperacionEstado.NoEncontrado, MensajeNoExiste);
            if (!await _repository.EliminarAsync(idSolicitud, idTarea))
                return new(TareaOperacionEstado.NoEncontrado, MensajeNoExiste);
            await _bitacora.RegistrarEliminacionAsync(usuarioId, Modulo, existente);
            return new(TareaOperacionEstado.Exito, "Tarea eliminada correctamente");
        }
        catch (MySqlException exception) when (exception.Number == 1451)
        {
            return new(TareaOperacionEstado.DatosRelacionados, MensajeRelacionado);
        }
        catch (Exception exception)
        {
            await _bitacora.RegistrarErrorAsync(usuarioId, Modulo, exception);
            throw;
        }
    }

    private static TareaOperacionResultado UsuarioInvalido()
        => new(TareaOperacionEstado.Validacion, "Revise los datos ingresados",
            Errores: new Dictionary<string, string[]> { ["idUsuario"] = [MensajeUsuarioNoExiste] });

    private static TareaOperacionResultado? Validar(TareaEntrada? entrada, DateTime? fechaOriginal)
    {
        if (entrada is null)
            return new(TareaOperacionEstado.Validacion, "Debe indicar los datos de la tarea");

        var errores = new Dictionary<string, string[]>();
        var descripcion = entrada.Descripcion?.Trim() ?? string.Empty;
        if (descripcion.Length == 0) errores["descripcion"] = ["La descripcion es requerida"];
        else if (descripcion.Length > DescripcionMaxima) errores["descripcion"] = ["La descripcion no puede superar 500 caracteres"];
        else if (!descripcion.Any(char.IsLetter)) errores["descripcion"] = ["La descripcion debe contener al menos una letra"];

        if (entrada.Fecha is null || entrada.Fecha.Value == default) errores["fecha"] = ["La fecha es requerida"];
        else if (entrada.Fecha.Value.Date < SemaforoSolicitud.FechaActual && entrada.Fecha.Value.Date != fechaOriginal?.Date)
            errores["fecha"] = ["La fecha no puede ser anterior a hoy"];

        if (entrada.IdUsuario is null or <= 0) errores["idUsuario"] = ["El usuario es requerido"];

        if (entrada.HorasInvertidas is null) errores["horasInvertidas"] = ["Las horas invertidas son requeridas"];
        else if (entrada.HorasInvertidas < HorasMinimas || entrada.HorasInvertidas > HorasMaximas
            || TieneMasDeDosDecimales(entrada.HorasInvertidas.Value))
            errores["horasInvertidas"] = ["Las horas invertidas deben ser mayores a 0 y no superar 999.99 con maximo dos decimales"];

        return errores.Count == 0 ? null : new(TareaOperacionEstado.Validacion, "Revise los datos ingresados", Errores: errores);
    }

    private static bool TieneMasDeDosDecimales(decimal valor) => decimal.Round(valor, 2) != valor;

    private static Tarea Construir(int idSolicitud, int idTarea, TareaEntrada entrada)
        => new()
        {
            IdTarea = idTarea,
            IdSolicitud = idSolicitud,
            IdUsuario = entrada.IdUsuario!.Value,
            Descripcion = entrada.Descripcion!.Trim(),
            Fecha = entrada.Fecha!.Value.Date,
            HorasInvertidas = entrada.HorasInvertidas!.Value
        };
}