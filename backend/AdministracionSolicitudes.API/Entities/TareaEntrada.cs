namespace AdministracionSolicitudes.API.Entities;

public sealed class TareaEntrada
{
    public string? Descripcion { get; set; }
    public DateTime? Fecha { get; set; }
    public int? IdUsuario { get; set; }
    public decimal? HorasInvertidas { get; set; }
}