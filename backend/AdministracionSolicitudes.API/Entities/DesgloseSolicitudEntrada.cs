namespace AdministracionSolicitudes.API.Entities;

public sealed class DesgloseSolicitudEntrada
{
    public int? Mes { get; set; }
    public int? Anio { get; set; }
    public decimal? Horas { get; set; }
    public decimal? Monto { get; set; }
    public string? Observaciones { get; set; }
    public decimal? PorcentajeCobro { get; set; }
}
