using AdministracionSolicitudes.API.Entities;

namespace AdministracionSolicitudes.API.Services;

public static class SolicitudValidacion
{
    public static Dictionary<string, string[]> Validar(SolicitudEntrada entrada, bool esEdicion)
    {
        var errores = new Dictionary<string, List<string>>();
        void Agregar(string campo, string mensaje)
        {
            if (!errores.TryGetValue(campo, out var mensajes))
                errores[campo] = mensajes = [];
            mensajes.Add(mensaje);
        }

        if (!esEdicion && string.IsNullOrWhiteSpace(entrada.ConsecutivoOficio))
            Agregar("consecutivoOficio", "El consecutivo de oficio es requerido");
        if (string.IsNullOrWhiteSpace(entrada.Titulo))
            Agregar("titulo", "El titulo es requerido");
        if (entrada.IdRepresentante is null or <= 0)
            Agregar("idRepresentante", "El representante es requerido");
        if (esEdicion && entrada.IdEstado is null or <= 0)
            Agregar("idEstado", "El estado es requerido");
        if (!entrada.FechaIngreso.HasValue || entrada.FechaIngreso.Value == default)
            Agregar("fechaIngreso", "La fecha de ingreso es requerida");

        var textos = new (string Campo, string Etiqueta, string? Valor, int Limite)[]
        {
            ("titulo", "El título", entrada.Titulo, 300),
            ("descripcion", "La descripción", entrada.Descripcion, 1000),
            ("observaciones", "Las observaciones", entrada.Observaciones, 1000),
            ("documentoInicio", "El documento de inicio", entrada.DocumentoInicio, 500),
            ("documentoRespuesta", "El documento de respuesta", entrada.DocumentoRespuesta, 500)
        };
        foreach (var texto in textos)
            if (texto.Valor?.Length > texto.Limite)
                Agregar(texto.Campo, $"{texto.Etiqueta} no puede superar los {texto.Limite} caracteres.");
        if (!esEdicion && entrada.ConsecutivoOficio?.Length > 50)
            Agregar("consecutivoOficio", "El consecutivo de oficio no puede superar los 50 caracteres.");

        var fechas = new (string Campo, string Etiqueta, DateTime? Valor, bool AdmiteFutura)[]
        {
            ("fechaIngreso", "La fecha de ingreso", entrada.FechaIngreso, false),
            ("fechaRespuesta", "La fecha de respuesta", entrada.FechaRespuesta, false),
            ("fechaInicio", "La fecha de inicio", entrada.FechaInicio, true)
        };
        foreach (var fecha in fechas)
        {
            if (!fecha.Valor.HasValue || (fecha.Campo == "fechaIngreso" && fecha.Valor.Value == default)) continue;
            if (fecha.Valor.Value.Year is < 2026 or > 2100)
                Agregar(fecha.Campo, $"{fecha.Etiqueta} debe estar entre el 01/01/2026 y el 31/12/2100.");
            else if (!fecha.AdmiteFutura && fecha.Valor.Value.Date > SemaforoSolicitud.FechaActual)
                Agregar(fecha.Campo, $"{fecha.Etiqueta} no puede ser futura.");
        }
        if (entrada.FechaIngreso.HasValue)
        {
            if (entrada.FechaRespuesta?.Date < entrada.FechaIngreso.Value.Date)
                Agregar("fechaRespuesta", "La fecha de respuesta no puede ser anterior a la fecha de ingreso.");
            if (entrada.FechaInicio?.Date < entrada.FechaIngreso.Value.Date)
                Agregar("fechaInicio", "La fecha de inicio no puede ser anterior a la fecha de ingreso.");
        }

        return errores.ToDictionary(par => par.Key, par => par.Value.Distinct().ToArray());
    }
}
