namespace AdministracionSolicitudes.API.Entities;

public sealed class ReporteFacturacionMensual
{
    public string ConsecutivoOficio { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public int Mes { get; set; }
    public int Anio { get; set; }
    public decimal Monto { get; set; }
    public decimal Iva { get; set; }
    public decimal Total { get; set; }
}

public sealed class ReporteFacturacionRespuesta
{
    public required IReadOnlyList<ReporteFacturacionMensual> Items { get; init; }
    public decimal TotalMonto { get; init; }
    public decimal TotalIva { get; init; }
    public decimal TotalGeneral { get; init; }
    public int Mes { get; init; }
    public int Anio { get; init; }
}
