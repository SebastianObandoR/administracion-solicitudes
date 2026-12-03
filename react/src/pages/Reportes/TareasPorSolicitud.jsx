import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import DataTable from "../../components/ui/DataTable";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getReporteTareasSolicitud, getSolicitudesReporte } from "../../services/reporteTareasSolicitudService";
import { logout } from "../../services/authService";
import { MESES, mostrarValidaciones, nombreMes } from "../Desgloses/desgloseUtils";
import "../../styles/solicitudes.css";

function TareasPorSolicitud() {
  const navigate = useNavigate();
  const [solicitudes, setSolicitudes] = useState([]);
  const [idSolicitud, setIdSolicitud] = useState("");
  const [mes, setMes] = useState(String(new Date().getMonth() + 1));
  const [anio, setAnio] = useState(String(new Date().getFullYear()));
  const [reporte, setReporte] = useState(null);
  const [cargando, setCargando] = useState(false);
  const consultaEnCurso = useRef(false);

  const cerrarSesion = () => {
    logout();
    navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
  };

  useEffect(() => {
    const controlador = new AbortController();
    const cargarSolicitudes = async () => {
      try {
        const datos = await getSolicitudesReporte(controlador.signal);
        if (controlador.signal.aborted) return;
        setSolicitudes(datos ?? []);
      } catch (error) {
        if (controlador.signal.aborted) return;
        if (error.response?.status === 401) {
          cerrarSesion();
          return;
        }
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudieron cargar las solicitudes",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
      }
    };
    cargarSolicitudes();
    return () => controlador.abort();
  }, []);

  const generarReporte = async (event) => {
    event.preventDefault();
    if (consultaEnCurso.current) return;
    const errores = [];
    if (!idSolicitud) errores.push("La solicitud es requerida");
    if (!mes) errores.push("El mes es requerido");
    const anioNumerico = Number(anio);
    if (!anio.trim()) errores.push("El anio es requerido");
    else if (!Number.isInteger(anioNumerico) || anioNumerico < 2000 || anioNumerico > 2100)
      errores.push("El anio debe estar entre 2000 y 2100");
    if (errores.length > 0) {
      await mostrarValidaciones(errores);
      return;
    }

    consultaEnCurso.current = true;
    setCargando(true);
    try {
      setReporte(await getReporteTareasSolicitud(Number(idSolicitud), Number(mes), anioNumerico));
    } catch (error) {
      if (error.response?.status === 401) {
        cerrarSesion();
        return;
      }
      setReporte(null);
      await Swal.fire({
        text: error.response?.data?.mensaje ?? "No se pudo generar el reporte de tareas por solicitud",
        icon: "error",
        confirmButtonText: "Aceptar"
      });
    } finally {
      consultaEnCurso.current = false;
      setCargando(false);
    }
  };

  const columns = [
    { key: "nombreUsuario", header: "Usuario", width: "18%" },
    { key: "fecha", header: "Fecha", width: "12%", render: (fila) => String(fila.fecha).slice(0, 10) },
    { key: "descripcion", header: "Descripcion de la tarea", width: "26%" },
    { key: "horasInvertidas", header: "Horas invertidas", width: "11%", render: (fila) => Number(fila.horasInvertidas).toFixed(2) },
    { key: "consecutivoOficio", header: "Consecutivo del oficio", width: "13%" },
    { key: "tituloSolicitud", header: "Titulo de la solicitud", width: "20%" }
  ];

  const filas = (reporte?.items ?? []).map((fila, indice) => ({ ...fila, clave: `${fila.fecha}-${indice}` }));

  return (
    <div className="crud-page solicitudes-page">
      <ModuleHeader title="Reporte de tareas de una solicitud por mes" />

      <ModulePanel title="Parametros del reporte">
        <form onSubmit={generarReporte} noValidate>
          <div className="solicitud-campos">
            <div className="solicitud-campo solicitud-campo-completo">
              <label htmlFor="idSolicitud" className="form-label crud-label">Solicitud</label>
              <select id="idSolicitud" className="form-select crud-input" value={idSolicitud}
                onChange={(event) => setIdSolicitud(event.target.value)} disabled={cargando}>
                <option value="">-- Seleccione --</option>
                {solicitudes.map((solicitud) => (
                  <option key={solicitud.idSolicitud} value={solicitud.idSolicitud}>
                    {solicitud.consecutivoOficio} - {solicitud.titulo}
                  </option>
                ))}
              </select>
            </div>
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
              <label htmlFor="anio" className="form-label crud-label">Anio</label>
              <input id="anio" className="form-control crud-input" type="number" min="2000" max="2100" step="1"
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
          <ModulePanel title={reporte ? `Tareas de ${nombreMes(reporte.mes)} ${reporte.anio}` : "Informacion"}>
            <DataTable
              columns={columns}
              rows={filas}
              keyField="clave"
              loading={cargando}
              emptyMessage="No hay tareas para los parametros seleccionados"
            />
            {reporte && !cargando && (
              <div className="table-responsive">
                <table className="table crud-table">
                  <tbody>
                    <tr>
                      <th style={{ width: "56%" }}>Total de horas invertidas en la solicitud por todos los usuarios</th>
                      <th style={{ width: "11%" }}>{Number(reporte.totalHoras).toFixed(2)}</th>
                      <th style={{ width: "33%" }}></th>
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

export default TareasPorSolicitud;