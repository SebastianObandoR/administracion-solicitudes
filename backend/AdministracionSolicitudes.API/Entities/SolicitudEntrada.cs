namespace AdministracionSolicitudes.API.Entities;

public sealed class SolicitudEntrada
{
    public string? ConsecutivoOficio { get; set; }
    public string? Titulo { get; set; }
    public string? Descripcion { get; set; }
    public string? Observaciones { get; set; }
    public string? DocumentoInicio { get; set; }
    public string? DocumentoRespuesta { get; set; }
    public int? IdRepresentante { get; set; }
    public int? IdEstado { get; set; }
    public DateTime? FechaIngreso { get; set; }
    public DateTime? FechaRespuesta { get; set; }
    public DateTime? FechaInicio { get; set; }
}

public sealed class SolicitudOpciones
{
    public required IReadOnlyList<Representante> Representantes { get; init; }
    public required IReadOnlyList<EstadoSolicitud> Estados { get; init; }
    public int IdEstadoNueva { get; init; }
    public DateOnly FechaActual { get; init; }
    public DateOnly FechaMinima { get; init; } = new(2026, 1, 1);
    public DateOnly FechaMaxima { get; init; } = new(2100, 12, 31);
}
