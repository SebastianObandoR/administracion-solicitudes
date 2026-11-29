using AdministracionSolicitudes.API.Entities;
using AdministracionSolicitudes.API.Services;
using Dapper;
using MySqlConnector;
using System.Data;
using System.Text.Json;

namespace AdministracionSolicitudes.API.Repository;

public sealed class SolicitudRepository : ISolicitudRepository
{
    private const string SelectBase = """
        SELECT s.id_solicitud AS IdSolicitud, s.consecutivo_oficio AS ConsecutivoOficio,
            s.titulo AS Titulo, s.descripcion AS Descripcion, s.observaciones AS Observaciones,
            s.documento_inicio AS DocumentoInicio, s.documento_respuesta AS DocumentoRespuesta,
            s.id_representante AS IdRepresentante, s.id_estado AS IdEstado,
            s.fecha_ingreso AS FechaIngreso, s.fecha_respuesta AS FechaRespuesta,
            s.fecha_inicio AS FechaInicio, r.nombre AS NombreRepresentante, e.nombre AS NombreEstado
        FROM solicitud s
        INNER JOIN representante r ON r.id_representante = s.id_representante
        INNER JOIN estadosolicitud e ON e.id_estado = s.id_estado
        """;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    private readonly IDbConnectionFactory _connectionFactory;

    public SolicitudRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<PagedResult<Solicitud>> ObtenerPaginaAsync(int pagina, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var total = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM solicitud;", transaction: transaction);
        var solicitudes = (await connection.QueryAsync<Solicitud>(
            SelectBase + " ORDER BY s.id_solicitud DESC LIMIT 5 OFFSET @Offset;",
            new { Offset = ((long)pagina - 1) * 5 }, transaction)).AsList();
        await AuditarAsync(connection, transaction, idUsuarioEjecutor, "CONSULT", "El usuario consulta solicitudes");
        transaction.Commit();
        return new PagedResult<Solicitud>
        {
            Items = solicitudes, PageNumber = pagina, PageSize = 5, TotalCount = total
        };
    }

    public async Task<Solicitud?> ObtenerPorIdAsync(int idSolicitud, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var solicitud = await LeerAsync(connection, transaction, idSolicitud);
        if (solicitud is not null)
            await AuditarAsync(connection, transaction, idUsuarioEjecutor, "CONSULT", "El usuario consulta solicitud");
        transaction.Commit();
        return solicitud;
    }

    public async Task<SolicitudOpciones> ObtenerOpcionesAsync(int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var representantes = (await connection.QueryAsync<Representante>("""
            SELECT id_representante AS IdRepresentante, nombre AS Nombre, correo AS Correo
            FROM representante ORDER BY nombre, id_representante;
            """, transaction: transaction)).AsList();
        var estados = (await connection.QueryAsync<EstadoSolicitud>("""
            SELECT id_estado AS IdEstado, nombre AS Nombre FROM estadosolicitud ORDER BY id_estado;
            """, transaction: transaction)).AsList();
        var estadoNueva = estados.SingleOrDefault(estado => string.Equals(
            estado.Nombre, "Nueva", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("No se encontró el estado Nueva en estadosolicitud.");
        await AuditarAsync(connection, transaction, idUsuarioEjecutor, "CONSULT", "El usuario consulta representantes");
        await AuditarAsync(connection, transaction, idUsuarioEjecutor, "CONSULT", "El usuario consulta estados de solicitudes");
        transaction.Commit();
        return new SolicitudOpciones
        {
            Representantes = representantes, Estados = estados, IdEstadoNueva = estadoNueva.IdEstado,
            FechaActual = DateOnly.FromDateTime(SemaforoSolicitud.FechaActual)
        };
    }

    public async Task<IReadOnlySet<DateTime>> ObtenerFeriadosAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        var fechas = await connection.QueryAsync<DateTime>("SELECT fecha FROM diaferiado;");
        return fechas.Select(fecha => fecha.Date).ToHashSet();
    }

    public async Task<SolicitudPersistenciaResultado> CrearAsync(SolicitudEntrada entrada, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var idEstadoNueva = await connection.QuerySingleOrDefaultAsync<int?>(
                "SELECT id_estado FROM estadosolicitud WHERE nombre = 'Nueva';", transaction: transaction)
                ?? throw new InvalidOperationException("No se encontró el estado Nueva en estadosolicitud.");
            const string sql = """
                INSERT INTO solicitud (consecutivo_oficio, titulo, descripcion, observaciones,
                    documento_inicio, documento_respuesta, id_representante, id_estado,
                    fecha_ingreso, fecha_respuesta, fecha_inicio)
                VALUES (@ConsecutivoOficio, @Titulo, @Descripcion, @Observaciones,
                    @DocumentoInicio, @DocumentoRespuesta, @IdRepresentante, @IdEstado,
                    @FechaIngreso, @FechaRespuesta, @FechaInicio);
                SELECT LAST_INSERT_ID();
                """;
            var parametros = Parametros(entrada, idEstadoNueva);
            var idSolicitud = await connection.ExecuteScalarAsync<int>(sql, parametros, transaction);
            var solicitud = (await LeerAsync(connection, transaction, idSolicitud))!;
            await AuditarAsync(connection, transaction, idUsuarioEjecutor, "CREATE",
                "CREATE " + JsonSerializer.Serialize(Payload(solicitud), JsonOptions));
            transaction.Commit();
            return new(SolicitudOperacionEstado.Exito, solicitud);
        }
        catch (MySqlException exception) when (exception.Number is 1062 or 1452)
        {
            transaction.Rollback();
            return new(exception.Number == 1062
                ? SolicitudOperacionEstado.ConsecutivoDuplicado : SolicitudOperacionEstado.ReferenciaInvalida);
        }
    }

    public async Task<SolicitudPersistenciaResultado> ActualizarAsync(
        int idSolicitud, SolicitudEntrada entrada, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var anterior = await LeerAsync(connection, transaction, idSolicitud, bloquear: true);
            if (anterior is null) return new(SolicitudOperacionEstado.NoEncontrada);
            const string sql = """
                UPDATE solicitud SET titulo = @Titulo, descripcion = @Descripcion,
                    observaciones = @Observaciones, documento_inicio = @DocumentoInicio,
                    documento_respuesta = @DocumentoRespuesta, id_representante = @IdRepresentante,
                    id_estado = @IdEstado, fecha_ingreso = @FechaIngreso,
                    fecha_respuesta = @FechaRespuesta, fecha_inicio = @FechaInicio
                WHERE id_solicitud = @IdSolicitud;
                """;
            var parametros = new DynamicParameters(Parametros(entrada, entrada.IdEstado!.Value));
            parametros.Add("IdSolicitud", idSolicitud);
            await connection.ExecuteAsync(sql, parametros, transaction);
            var actual = (await LeerAsync(connection, transaction, idSolicitud))!;
            await AuditarAsync(connection, transaction, idUsuarioEjecutor, "UPDATE",
                "UPDATE " + JsonSerializer.Serialize(new { anterior = Payload(anterior), actual = Payload(actual) }, JsonOptions));
            transaction.Commit();
            return new(SolicitudOperacionEstado.Exito, actual);
        }
        catch (MySqlException exception) when (exception.Number == 1452)
        {
            transaction.Rollback();
            return new(SolicitudOperacionEstado.ReferenciaInvalida);
        }
    }

    public async Task<SolicitudPersistenciaResultado> EliminarAsync(int idSolicitud, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var solicitud = await LeerAsync(connection, transaction, idSolicitud, bloquear: true);
            if (solicitud is null) return new(SolicitudOperacionEstado.NoEncontrada);
            var tieneRelacionados = await connection.ExecuteScalarAsync<bool>("""
                SELECT EXISTS(SELECT 1 FROM desglosesolicitud WHERE id_solicitud = @IdSolicitud)
                    OR EXISTS(SELECT 1 FROM tarea WHERE id_solicitud = @IdSolicitud)
                    OR EXISTS(SELECT 1 FROM historialestadosolicitud WHERE id_solicitud = @IdSolicitud);
                """, new { IdSolicitud = idSolicitud }, transaction);
            if (tieneRelacionados) return new(SolicitudOperacionEstado.DatosRelacionados);
            await connection.ExecuteAsync("DELETE FROM solicitud WHERE id_solicitud = @IdSolicitud;",
                new { IdSolicitud = idSolicitud }, transaction);
            await AuditarAsync(connection, transaction, idUsuarioEjecutor, "DELETE",
                "DELETE " + JsonSerializer.Serialize(Payload(solicitud), JsonOptions));
            transaction.Commit();
            return new(SolicitudOperacionEstado.Exito);
        }
        catch (MySqlException exception) when (exception.Number == 1451)
        {
            transaction.Rollback();
            return new(SolicitudOperacionEstado.DatosRelacionados);
        }
    }

    private static object Parametros(SolicitudEntrada entrada, int idEstado) => new
    {
        ConsecutivoOficio = entrada.ConsecutivoOficio?.Trim(), Titulo = entrada.Titulo!.Trim(),
        entrada.Descripcion, entrada.Observaciones, entrada.DocumentoInicio, entrada.DocumentoRespuesta,
        entrada.IdRepresentante, IdEstado = idEstado, FechaIngreso = entrada.FechaIngreso!.Value.Date,
        FechaRespuesta = entrada.FechaRespuesta?.Date, FechaInicio = entrada.FechaInicio?.Date
    };

    private static Task<Solicitud?> LeerAsync(IDbConnection connection, IDbTransaction transaction,
        int idSolicitud, bool bloquear = false)
        => connection.QuerySingleOrDefaultAsync<Solicitud>(
            SelectBase + " WHERE s.id_solicitud = @IdSolicitud" + (bloquear ? " FOR UPDATE;" : ";"),
            new { IdSolicitud = idSolicitud }, transaction);

    private static object Payload(Solicitud solicitud) => new
    {
        solicitud.IdSolicitud, solicitud.ConsecutivoOficio, solicitud.Titulo, solicitud.Descripcion,
        solicitud.Observaciones, solicitud.DocumentoInicio, solicitud.DocumentoRespuesta,
        solicitud.IdRepresentante, solicitud.IdEstado, solicitud.FechaIngreso,
        solicitud.FechaRespuesta, solicitud.FechaInicio
    };

    private static Task AuditarAsync(IDbConnection connection, IDbTransaction transaction,
        int idUsuarioEjecutor, string accion, string descripcion)
        => connection.ExecuteAsync("""
            INSERT INTO bitacora (id_usuario, modulo, accion, descripcion, fecha)
            VALUES (@IdUsuarioEjecutor, 'Solicitudes', @Accion, @Descripcion, NOW());
            """, new { IdUsuarioEjecutor = idUsuarioEjecutor, Accion = accion, Descripcion = descripcion }, transaction);
}
