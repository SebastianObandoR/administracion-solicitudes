using AdministracionSolicitudes.API.Entities;
using Dapper;
using MySqlConnector;
using System.Data;
using System.Text.Json;

namespace AdministracionSolicitudes.API.Repository;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private const string ColumnasPublicas = """
        id_usuario AS IdUsuario, nombre_usuario AS NombreUsuario,
        nombre_completo AS NombreCompleto, correo AS Correo, estado AS Estado,
        intentos_fallidos AS IntentosFallidos, fecha_creacion AS FechaCreacion,
        fecha_modificacion AS FechaModificacion
        """;
    private readonly IDbConnectionFactory _connectionFactory;

    public UsuarioRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> EsUsuarioActivoAsync(int idUsuario)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM usuarios WHERE id_usuario = @IdUsuario AND estado = @Estado);",
            new { IdUsuario = idUsuario, Estado = EstadoUsuario.Activo });
    }

    public async Task<PagedResult<UsuarioRespuesta>> ObtenerPaginaAsync(
        int pagina, int tamanoPagina, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var total = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM usuarios;", transaction: transaction);
        var usuarios = (await connection.QueryAsync<UsuarioRespuesta>(
            $"SELECT {ColumnasPublicas} FROM usuarios ORDER BY nombre_usuario, id_usuario LIMIT @Cantidad OFFSET @Offset;",
            new { Cantidad = tamanoPagina, Offset = (long)(pagina - 1) * tamanoPagina }, transaction)).AsList();
        await RegistrarBitacoraAsync(connection, transaction, idUsuarioEjecutor,
            "CONSULT", "El usuario consulta usuarios");
        transaction.Commit();
        return new PagedResult<UsuarioRespuesta>
        {
            Items = usuarios, PageNumber = pagina, PageSize = tamanoPagina, TotalCount = total
        };
    }

    public async Task<UsuarioRespuesta?> ObtenerPorIdAsync(int idUsuario, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var usuario = await LeerUsuarioAsync(connection, transaction, idUsuario);
        await RegistrarBitacoraAsync(connection, transaction, idUsuarioEjecutor,
            "CONSULT", "El usuario consulta usuario");
        transaction.Commit();
        return usuario;
    }

    public async Task<UsuarioPersistenciaResultado> CrearAsync(Usuario usuario, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO usuarios
                    (nombre_usuario, nombre_completo, correo, contrasena_cifrada,
                     nonce_contrasena, tag_contrasena, estado, intentos_fallidos, fecha_creacion)
                VALUES
                    (@NombreUsuario, @NombreCompleto, @Correo, @ContrasenaCifrada,
                     @NonceContrasena, @TagContrasena, @Estado, 0, NOW());
                SELECT LAST_INSERT_ID();
                """;
            var idUsuario = await connection.ExecuteScalarAsync<int>(sql, usuario, transaction);
            var creado = (await LeerUsuarioAsync(connection, transaction, idUsuario))!;
            await RegistrarBitacoraAsync(connection, transaction, idUsuarioEjecutor,
                "CREATE", "Se crea usuario: " + JsonSerializer.Serialize(creado));
            transaction.Commit();
            return new(UsuarioOperacionEstado.Exito, creado);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            transaction.Rollback();
            return new(UsuarioOperacionEstado.Duplicado);
        }
    }

    public async Task<UsuarioPersistenciaResultado> ActualizarAsync(Usuario usuario, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var anterior = await LeerUsuarioAsync(connection, transaction, usuario.IdUsuario, bloquear: true);
            if (anterior is null) return new(UsuarioOperacionEstado.NoEncontrado);
            const string sql = """
                UPDATE usuarios SET nombre_usuario = @NombreUsuario, nombre_completo = @NombreCompleto,
                    correo = @Correo, contrasena_cifrada = @ContrasenaCifrada,
                    nonce_contrasena = @NonceContrasena, tag_contrasena = @TagContrasena,
                    intentos_fallidos = CASE WHEN estado <> @Estado AND @Estado = 1 THEN 0 ELSE intentos_fallidos END,
                    estado = @Estado, fecha_modificacion = NOW()
                WHERE id_usuario = @IdUsuario;
                """;
            await connection.ExecuteAsync(sql, usuario, transaction);
            var actual = (await LeerUsuarioAsync(connection, transaction, usuario.IdUsuario))!;
            await AuditarActualizacionAsync(connection, transaction, idUsuarioEjecutor, anterior, actual);
            transaction.Commit();
            return new(UsuarioOperacionEstado.Exito, actual);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            transaction.Rollback();
            return new(UsuarioOperacionEstado.Duplicado);
        }
    }

    public async Task<UsuarioPersistenciaResultado> CambiarEstadoAsync(
        int idUsuario, EstadoUsuario estado, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var anterior = await LeerUsuarioAsync(connection, transaction, idUsuario, bloquear: true);
        if (anterior is null) return new(UsuarioOperacionEstado.NoEncontrado);
        await connection.ExecuteAsync("""
            UPDATE usuarios SET estado = @Estado,
                intentos_fallidos = CASE WHEN @Estado = 1 THEN 0 ELSE intentos_fallidos END,
                fecha_modificacion = NOW()
            WHERE id_usuario = @IdUsuario;
            """, new { IdUsuario = idUsuario, Estado = estado }, transaction);
        var actual = (await LeerUsuarioAsync(connection, transaction, idUsuario))!;
        await AuditarActualizacionAsync(connection, transaction, idUsuarioEjecutor, anterior, actual);
        transaction.Commit();
        return new(UsuarioOperacionEstado.Exito, actual);
    }

    public async Task<UsuarioPersistenciaResultado> EliminarAsync(int idUsuario, int idUsuarioEjecutor)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var usuario = await LeerUsuarioAsync(connection, transaction, idUsuario, bloquear: true);
            if (usuario is null) return new(UsuarioOperacionEstado.NoEncontrado);
            var tieneRelacionados = await connection.ExecuteScalarAsync<bool>("""
                SELECT EXISTS(SELECT 1 FROM tarea WHERE id_usuario = @IdUsuario)
                    OR EXISTS(SELECT 1 FROM historialestadosolicitud WHERE id_usuario = @IdUsuario);
                """, new { IdUsuario = idUsuario }, transaction);
            if (tieneRelacionados) return new(UsuarioOperacionEstado.DatosRelacionados);

            await RegistrarBitacoraAsync(connection, transaction, idUsuarioEjecutor, "DELETE",
                "Se elimina usuario: " + JsonSerializer.Serialize(new { idUsuarioEjecutor, usuario }));
            await connection.ExecuteAsync("DELETE FROM usuarios WHERE id_usuario = @IdUsuario;",
                new { IdUsuario = idUsuario }, transaction);
            transaction.Commit();
            return new(UsuarioOperacionEstado.Exito);
        }
        catch (MySqlException exception) when (exception.Number == 1451)
        {
            transaction.Rollback();
            return new(UsuarioOperacionEstado.DatosRelacionados);
        }
    }

    private static Task<UsuarioRespuesta?> LeerUsuarioAsync(
        IDbConnection connection, IDbTransaction transaction, int idUsuario, bool bloquear = false)
    {
        var sql = $"SELECT {ColumnasPublicas} FROM usuarios WHERE id_usuario = @IdUsuario"
            + (bloquear ? " FOR UPDATE;" : ";");
        return connection.QuerySingleOrDefaultAsync<UsuarioRespuesta>(sql, new { IdUsuario = idUsuario }, transaction);
    }

    private static Task AuditarActualizacionAsync(IDbConnection connection, IDbTransaction transaction,
        int idUsuarioEjecutor, UsuarioRespuesta anterior, UsuarioRespuesta actual)
    {
        return RegistrarBitacoraAsync(connection, transaction, idUsuarioEjecutor, "UPDATE",
            "Se actualiza usuario: " + JsonSerializer.Serialize(new { anterior, actual }));
    }

    private static Task RegistrarBitacoraAsync(IDbConnection connection, IDbTransaction transaction,
        int idUsuarioEjecutor, string accion, string descripcion)
    {
        return connection.ExecuteAsync("""
            INSERT INTO bitacora (id_usuario, modulo, accion, descripcion, fecha)
            VALUES (@IdUsuarioEjecutor, 'Usuarios', @Accion, @Descripcion, NOW());
            """, new { IdUsuarioEjecutor = idUsuarioEjecutor, Accion = accion, Descripcion = descripcion }, transaction);
    }
}
