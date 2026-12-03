import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import DataTable from "../../components/ui/DataTable";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getReporteTareasUsuario, getUsuariosReporteTareas } from "../../services/reporteTareasUsuarioService";
import { logout } from "../../services/authService";
import { MESES, formatearMonto, mostrarValidaciones, nombreMes } from "../Desgloses/desgloseUtils";
import "../../styles/solicitudes.css";

function mostrarFecha(fecha) {
  if (!fecha) return "-";
  const [anio, mes, dia] = fecha.slice(0, 10).split("-");
  return `${dia}/${mes}/${anio}`;
}

function TareasPorUsuario() {
  const navigate = useNavigate();
  const [usuarios, setUsuarios] = useState([]);
  const [idUsuario, setIdUsuario] = useState("");
  const [mes, setMes] = useState(String(new Date().getMonth() + 1));
  const [anio, setAnio] = useState(String(new Date().getFullYear()));
  const [reporte, setReporte] = useState(null);
  const [cargando, setCargando] = useState(false);
  const [cargandoUsuarios, setCargandoUsuarios] = useState(true);
  const consultaEnCurso = useRef(false);

  useEffect(() => {
    const controlador = new AbortController();
    const cargarUsuarios = async () => {
      try {
        const lista = await getUsuariosReporteTareas(controlador.signal);
        if (controlador.signal.aborted) return;
        setUsuarios(lista);
      } catch (error) {
        if (controlador.signal.aborted) return;
        if (error.response?.status === 401) {
          logout();
          navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
          return;
        }
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudo cargar la lista de usuarios",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
      } finally {
        if (!controlador.signal.aborted) setCargandoUsuarios(false);
      }
    };
    cargarUsuarios();
    return () => controlador.abort();
  }, [navigate]);

  const generarReporte = async (event) => {
    event.preventDefault();
    if (consultaEnCurso.current) return;
    const errores = [];
    if (!idUsuario) errores.push("El usuario es requerido");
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
      setReporte(await getReporteTareasUsuario(Number(idUsuario), Number(mes), anioNumerico));
    } catch (error) {
      if (error.response?.status === 401) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }
      setReporte(null);
      await Swal.fire({
        text: error.response?.data?.mensaje ?? "No se pudo generar el reporte de tareas por usuario",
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
    { key: "fecha", header: "Fecha", width: "11%", render: (fila) => mostrarFecha(fila.fecha) },
    { key: "descripcion", header: "Descripcion de la tarea", width: "26%" },
    { key: "horasInvertidas", header: "Horas invertidas", width: "11%", render: (fila) => formatearMonto(fila.horasInvertidas) },
    { key: "consecutivoOficio", header: "Consecutivo del oficio", width: "14%" },
    { key: "tituloSolicitud", header: "Titulo de la solicitud", width: "20%" }
  ];

  const filas = (reporte?.items ?? []).map((fila, indice) => ({ ...fila, clave: `${fila.fecha}-${indice}` }));
  const usuarioSeleccionado = usuarios.find((usuario) => String(usuario.idUsuario) === String(reporte?.idUsuario));

  return (
    <div className="crud-page solicitudes-page">
      <ModuleHeader title="Reporte de Tareas por Usuario" />

      <ModulePanel title="Parametros del reporte">
        <form onSubmit={generarReporte} noValidate>
          <div className="solicitud-campos">
            <div className="solicitud-campo solicitud-campo-completo">
              <label htmlFor="idUsuario" className="form-label crud-label">Usuario</label>
              <select id="idUsuario" className="form-select crud-input" value={idUsuario}
                onChange={(event) => setIdUsuario(event.target.value)} disabled={cargando || cargandoUsuarios}>
                <option value="">-- Seleccione --</option>
                {usuarios.map((usuario) => (
                  <option key={usuario.idUsuario} value={usuario.idUsuario}>{usuario.nombreCompleto}</option>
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
            <ActionButton icon="bi-search" type="submit" disabled={cargando || cargandoUsuarios}>Generar reporte</ActionButton>
          </div>
        </form>
      </ModulePanel>

      {(reporte || cargando) && (
        <div className="mt-4">
          <ModulePanel title={reporte ? `Tareas de ${usuarioSeleccionado?.nombreCompleto ?? "usuario"} en ${nombreMes(reporte.mes)} ${reporte.anio}` : "Informacion"}>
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
                      <th colSpan={3} style={{ width: "55%" }}>Total de horas invertidas por el usuario entre todas las solicitudes</th>
                      <th style={{ width: "11%" }}>{formatearMonto(reporte.totalHoras)}</th>
                      <th colSpan={2} style={{ width: "34%" }}></th>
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

export default TareasPorUsuario;