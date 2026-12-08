namespace AdministracionSolicitudes.API.Entities
{
    public sealed class ReporteTareasSolicitudRespuesta
    {
        public required IReadOnlyList<TareaReporte> Items { get; init; }
        public decimal TotalHoras { get; init; }
        public int IdSolicitud { get; init; }
        public int Mes { get; init; }
        public int Anio { get; init; }
    }
}
