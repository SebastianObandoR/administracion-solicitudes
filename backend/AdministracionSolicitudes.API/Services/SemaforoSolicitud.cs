using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public static class SemaforoSolicitud
{
    public static DateTime FechaActual => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
        DateTime.UtcNow, "America/Costa_Rica").Date;

    public static string Evaluar(Solicitud solicitud, IReadOnlySet<DateTime> feriados, DateTime hoy)
    {
        if (string.Equals(solicitud.NombreEstado, "Vencida", StringComparison.OrdinalIgnoreCase))
            return "vencida";

        if (solicitud.FechaRespuesta.HasValue
            || string.Equals(solicitud.NombreEstado, "Finalizada", StringComparison.OrdinalIgnoreCase))
            return "sinAlerta";

        var fechaLimite = CalcularFechaLimite(solicitud.FechaIngreso, feriados);
        if (hoy.Date > fechaLimite) return "vencida";
        if (hoy.Date == fechaLimite) return "venceHoy";

        return string.Equals(solicitud.NombreEstado, "Nueva", StringComparison.OrdinalIgnoreCase)
            ? "nueva" : "sinAlerta";
    }

    public static DateTime CalcularFechaLimite(DateTime fechaIngreso, IReadOnlySet<DateTime> feriados)
    {
        var fecha = fechaIngreso.Date;
        var diasSumados = 0;
        while (diasSumados < 5)
        {
            fecha = fecha.AddDays(1);
            if (fecha.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
                && !feriados.Contains(fecha))
                diasSumados++;
        }
        return fecha;
    }
}
