using AdministracionSolicitudes.API.Entities;
using Dapper;

namespace AdministracionSolicitudes.API.Repository;

public sealed class TareaRepository : ITareaRepository
{
    private const string ColumnasTarea = """
        t.id_tarea AS IdTarea, t.id_solicitud AS IdSolicitud, t.id_usuario AS IdUsuario,
        u.nombre_completo AS NombreUsuario, t.descripcion AS Descripcion,
        t.fecha AS Fecha, t.horas_invertidas AS HorasInvertidas
        """;

    private readonly IDbConnectionFactory _connectionFactory;

    public TareaRepository(IDbConnectionFactory connectionFactory)
        => _connectionFactory = connectionFactory;

    public async Task<PagedResult<Tarea>> ObtenerPaginaAsync(int idSolicitud, int pagina, int tamanoPagina)
    {
        const string countSql = "SELECT COUNT(*) FROM tarea WHERE id_solicitud = @IdSolicitud;";
        var itemsSql = $"""
            SELECT {ColumnasTarea}
            FROM tarea t
            INNER JOIN usuarios u ON u.id_usuario = t.id_usuario
            WHERE t.id_solicitud = @IdSolicitud
            ORDER BY t.fecha DESC, t.id_tarea DESC
            LIMIT @TamanoPagina OFFSET @Offset;
            """;

        using var connection = _connectionFactory.CreateConnection();
        var parametros = new { IdSolicitud = idSolicitud, TamanoPagina = tamanoPagina, Offset = (long)(pagina - 1) * tamanoPagina };
        var total = await connection.ExecuteScalarAsync<int>(countSql, parametros);
        var items = (await connection.QueryAsync<Tarea>(itemsSql, parametros)).AsList();
        return new PagedResult<Tarea>
        {
            Items = items,
            PageNumber = pagina,
            PageSize = tamanoPagina,
            TotalCount = total
        };
    }

    public async Task<Tarea?> ObtenerPorIdAsync(int idSolicitud, int idTarea)
    {
        var sql = $"""
            SELECT {ColumnasTarea}
            FROM tarea t
            INNER JOIN usuarios u ON u.id_usuario = t.id_usuario
            WHERE t.id_tarea = @IdTarea AND t.id_solicitud = @IdSolicitud
            LIMIT 1;
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Tarea>(sql, new { IdSolicitud = idSolicitud, IdTarea = idTarea });
    }

    public async Task<IReadOnlyList<UsuarioOpcion>> ObtenerUsuariosAsync()
    {
        const string sql = """
            SELECT id_usuario AS IdUsuario, nombre_usuario AS NombreUsuario, nombre_completo AS NombreCompleto
            FROM usuarios
            ORDER BY nombre_completo;
            """;
        using var connection = _connectionFactory.CreateConnection();
        return (await connection.QueryAsync<UsuarioOpcion>(sql)).AsList();
    }

    public async Task<bool> SolicitudExisteAsync(int idSolicitud)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM solicitud WHERE id_solicitud = @IdSolicitud);";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { IdSolicitud = idSolicitud });
    }

    public async Task<bool> UsuarioExisteAsync(int idUsuario)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM usuarios WHERE id_usuario = @IdUsuario);";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { IdUsuario = idUsuario });
    }

    public async Task<int> CrearAsync(Tarea tarea)
    {
        const string sql = """
            INSERT INTO tarea (id_solicitud, id_usuario, descripcion, fecha, horas_invertidas)
            VALUES (@IdSolicitud, @IdUsuario, @Descripcion, @Fecha, @HorasInvertidas);
            SELECT LAST_INSERT_ID();
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(sql, tarea);
    }

    public async Task<bool> ActualizarAsync(Tarea tarea)
    {
        const string sql = """
            UPDATE tarea
            SET id_usuario = @IdUsuario,
                descripcion = @Descripcion,
                fecha = @Fecha,
                horas_invertidas = @HorasInvertidas
            WHERE id_tarea = @IdTarea AND id_solicitud = @IdSolicitud;
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteAsync(sql, tarea) > 0;
    }

    public async Task<bool> EliminarAsync(int idSolicitud, int idTarea)
    {
        const string sql = "DELETE FROM tarea WHERE id_tarea = @IdTarea AND id_solicitud = @IdSolicitud;";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteAsync(sql, new { IdSolicitud = idSolicitud, IdTarea = idTarea }) > 0;
    }
}