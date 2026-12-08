using AdministracionSolicitudes.API.Entities;
using Dapper;

namespace AdministracionSolicitudes.API.Repository;

public sealed class DesgloseSolicitudRepository : IDesgloseSolicitudRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DesgloseSolicitudRepository(IDbConnectionFactory connectionFactory)
        => _connectionFactory = connectionFactory;

    public async Task<PagedResult<DesgloseSolicitud>> ObtenerPaginaAsync(int idSolicitud, int pagina, int tamanoPagina)
    {
        const string countSql = "SELECT COUNT(*) FROM desglosesolicitud WHERE id_solicitud = @IdSolicitud;";
        const string itemsSql = """
            SELECT id_solicitud AS IdSolicitud, mes AS Mes, anio AS Anio,
                   horas AS Horas, monto AS Monto, iva AS Iva, total AS Total,
                   observaciones AS Observaciones, porcentaje_cobro AS PorcentajeCobro
            FROM desglosesolicitud
            WHERE id_solicitud = @IdSolicitud
            ORDER BY anio DESC, mes DESC
            LIMIT @TamanoPagina OFFSET @Offset;
            """;

        using var connection = _connectionFactory.CreateConnection();
        var parametros = new { IdSolicitud = idSolicitud, TamanoPagina = tamanoPagina, Offset = (pagina - 1) * tamanoPagina };
        var total = await connection.ExecuteScalarAsync<int>(countSql, parametros);
        var items = (await connection.QueryAsync<DesgloseSolicitud>(itemsSql, parametros)).AsList();
        return new PagedResult<DesgloseSolicitud>
        {
            Items = items,
            PageNumber = pagina,
            PageSize = tamanoPagina,
            TotalCount = total
        };
    }

    public async Task<DesgloseSolicitud?> ObtenerPorIdAsync(int idSolicitud, int mes, int anio)
    {
        const string sql = """
            SELECT id_solicitud AS IdSolicitud, mes AS Mes, anio AS Anio,
                   horas AS Horas, monto AS Monto, iva AS Iva, total AS Total,
                   observaciones AS Observaciones, porcentaje_cobro AS PorcentajeCobro
            FROM desglosesolicitud
            WHERE id_solicitud = @IdSolicitud AND mes = @Mes AND anio = @Anio;
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<DesgloseSolicitud>(sql, new { IdSolicitud = idSolicitud, Mes = mes, Anio = anio });
    }

    public async Task<bool> ExisteAsync(int idSolicitud, int mes, int anio, int? mesOriginal = null, int? anioOriginal = null)
    {
        const string sql = """
            SELECT COUNT(*) FROM desglosesolicitud
            WHERE id_solicitud = @IdSolicitud AND mes = @Mes AND anio = @Anio
              AND (@MesOriginal IS NULL OR mes <> @MesOriginal OR anio <> @AnioOriginal);
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(sql, new { IdSolicitud = idSolicitud, Mes = mes, Anio = anio, MesOriginal = mesOriginal, AnioOriginal = anioOriginal }) > 0;
    }

    public async Task<bool> SolicitudExisteAsync(int idSolicitud)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM solicitud WHERE id_solicitud = @IdSolicitud);";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { IdSolicitud = idSolicitud });
    }

    public async Task<bool> SolicitudTieneParticipacionAprobadaAsync(int idSolicitud)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM participacion WHERE id_solicitud = @IdSolicitud AND aprobada = 1);";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteScalarAsync<bool>(sql, new { IdSolicitud = idSolicitud });
    }

    public async Task CrearAsync(DesgloseSolicitud desglose)
    {
        const string sql = """
            INSERT INTO desglosesolicitud
                (id_solicitud, mes, anio, horas, monto, iva, total, observaciones, porcentaje_cobro)
            VALUES
                (@IdSolicitud, @Mes, @Anio, @Horas, @Monto, @Iva, @Total, @Observaciones, @PorcentajeCobro);
            """;
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(sql, desglose);
    }

    public async Task<bool> ActualizarAsync(DesgloseSolicitud desglose, int mesOriginal, int anioOriginal)
    {
        const string sql = """
            UPDATE desglosesolicitud SET
                mes = @Mes, anio = @Anio, horas = @Horas, monto = @Monto,
                iva = @Iva, total = @Total, observaciones = @Observaciones,
                porcentaje_cobro = @PorcentajeCobro
            WHERE id_solicitud = @IdSolicitud AND mes = @MesOriginal AND anio = @AnioOriginal;
            """;
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteAsync(sql, new
        {
            desglose.IdSolicitud, desglose.Mes, desglose.Anio, desglose.Horas,
            desglose.Monto, desglose.Iva, desglose.Total, desglose.Observaciones,
            desglose.PorcentajeCobro, MesOriginal = mesOriginal, AnioOriginal = anioOriginal
        }) > 0;
    }

    public async Task<bool> EliminarAsync(int idSolicitud, int mes, int anio)
    {
        const string sql = "DELETE FROM desglosesolicitud WHERE id_solicitud = @IdSolicitud AND mes = @Mes AND anio = @Anio;";
        using var connection = _connectionFactory.CreateConnection();
        return await connection.ExecuteAsync(sql, new { IdSolicitud = idSolicitud, Mes = mes, Anio = anio }) > 0;
    }
}
