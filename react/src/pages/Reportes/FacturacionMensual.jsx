import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import DataTable from "../../components/ui/DataTable";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getReporteFacturacion } from "../../services/facturacionService";
import { logout } from "../../services/authService";
import { MESES, formatearMonto, mostrarValidaciones, nombreMes } from "../Desgloses/desgloseUtils";
import "../../styles/solicitudes.css";

function FacturacionMensual() {
  const navigate = useNavigate();
  const [mes, setMes] = useState(String(new Date().getMonth() + 1));
  const [anio, setAnio] = useState(String(new Date().getFullYear()));
  const [reporte, setReporte] = useState(null);
  const [cargando, setCargando] = useState(false);
  const consultaEnCurso = useRef(false);

  const generarReporte = async (event) => {
    event.preventDefault();
    if (consultaEnCurso.current) return;
    const errores = [];
    if (!mes) errores.push("El mes es requerido.");
    const anioNumerico = Number(anio);
    if (!anio.trim()) errores.push("El año es requerido.");
    else if (!Number.isInteger(anioNumerico) || anioNumerico < 1 || anioNumerico > 9999)
      errores.push("El año debe estar entre 1 y 9999.");
    if (errores.length > 0) {
      await mostrarValidaciones(errores);
      return;
    }

    consultaEnCurso.current = true;
    setCargando(true);
    try {
      setReporte(await getReporteFacturacion(Number(mes), anioNumerico));
    } catch (error) {
      if (error.response?.status === 401) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }
      setReporte(null);
      await Swal.fire({
        text: error.response?.data?.mensaje ?? "No se pudo generar el reporte de facturación.",
        icon: "error",
        confirmButtonText: "Aceptar"
      });
    } finally {
      consultaEnCurso.current = false;
      setCargando(false);
    }
  };

  const columns = [
    { key: "consecutivoOficio", header: "Consecutivo", width: "15%" },
    { key: "titulo", header: "Título", width: "29%" },
    { key: "mes", header: "Mes", width: "11%", render: (fila) => nombreMes(fila.mes) },
    { key: "anio", header: "Año", width: "8%" },
    { key: "monto", header: "Monto", width: "13%", render: (fila) => formatearMonto(fila.monto) },
    { key: "iva", header: "IVA", width: "11%", render: (fila) => formatearMonto(fila.iva) },
    { key: "total", header: "Total", width: "13%", render: (fila) => formatearMonto(fila.total) }
  ];

  const filas = (reporte?.items ?? []).map((fila, indice) => ({ ...fila, clave: `${fila.consecutivoOficio}-${indice}` }));

  return (
    <div className="crud-page solicitudes-page">
      <ModuleHeader title="Reporte de Facturación Mensual" />

      <ModulePanel title="Parámetros del reporte">
        <form onSubmit={generarReporte} noValidate>
          <div className="solicitud-campos">
            <div className="solicitud-campo">
              <label htmlFor="mes" className="form-label crud-label">Mes</label>
              <select id="mes" className="form-select crud-input" value={mes}
                onChange={(event) => setMes(event.target.value)} disabled={cargando}>
                <option value="">-- Seleccione --</option>
                {MESES.map((nombre, indice) => (
                  <option key={nombre} value={indice + 1}>{nombre}</option>
                ))}
              </select>
            </div>
            <div className="solicitud-campo">
              <label htmlFor="anio" className="form-label crud-label">Año</label>
              <input id="anio" className="form-control crud-input" type="number" min="1" max="9999" step="1"
                value={anio} onChange={(event) => setAnio(event.target.value)} disabled={cargando} />
            </div>
          </div>
          <div className="mt-3">
            <ActionButton icon="bi-search" type="submit" disabled={cargando}>Generar reporte</ActionButton>
          </div>
        </form>
      </ModulePanel>

      {(reporte || cargando) && (
        <div className="mt-4">
          <ModulePanel title={reporte ? `Facturación de ${nombreMes(reporte.mes)} ${reporte.anio}` : "Información"}>
            <DataTable
              columns={columns}
              rows={filas}
              keyField="clave"
              loading={cargando}
              emptyMessage="No hay montos por facturar para el mes y año seleccionados."
            />
            {reporte && !cargando && (
              <div className="table-responsive">
                <table className="table crud-table">
                  <tbody>
                    <tr>
                      <th style={{ width: "63%" }}>Total de todas las solicitudes</th>
                      <th style={{ width: "13%" }}>{formatearMonto(reporte.totalMonto)}</th>
                      <th style={{ width: "11%" }}>{formatearMonto(reporte.totalIva)}</th>
                      <th style={{ width: "13%" }}>{formatearMonto(reporte.totalGeneral)}</th>
                    </tr>
                  </tbody>
                </table>
              </div>
            )}
          </ModulePanel>
        </div>
      )}
    </div>
  );
}

export default FacturacionMensual;
