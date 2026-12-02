import { useEffect, useRef, useState } from "react";
import { useNavigate, useOutletContext, useParams } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { createTarea, getOpcionesTarea, getTarea, updateTarea } from "../../services/tareaService";
import { getSolicitudById } from "../../services/solicitudService";
import { logout } from "../../services/authService";
import { mostrarValidaciones } from "../Desgloses/desgloseUtils";
import "../../styles/solicitudes.css";

const DESCRIPCION_MAXIMA = 500;
const HORAS_MINIMAS = 0.01;
const HORAS_MAXIMAS = 999.99;
const DECIMAL_VALIDO = /^\d+(\.\d{1,2})?$/;

const datosIniciales = {
  descripcion: "",
  fecha: "",
  idUsuario: "",
  horasInvertidas: ""
};

function validarDatos(datos, opciones, fechaOriginal) {
  const errores = [];
  const descripcion = datos.descripcion.trim();
  if (!descripcion) errores.push("La descripcion es requerida");
  else if (descripcion.length > DESCRIPCION_MAXIMA) errores.push("La descripcion no puede superar 500 caracteres");
  else if (!/\p{L}/u.test(descripcion)) errores.push("La descripcion debe contener al menos una letra");

  if (!datos.fecha) errores.push("La fecha es requerida");
  else if (datos.fecha < opciones.fechaActual && datos.fecha !== fechaOriginal)
    errores.push("La fecha no puede ser anterior a hoy");

  if (!datos.idUsuario) errores.push("El usuario es requerido");

  const horas = String(datos.horasInvertidas).trim();
  if (!horas) errores.push("Las horas invertidas son requeridas");
  else if (!DECIMAL_VALIDO.test(horas) || Number(horas) < HORAS_MINIMAS || Number(horas) > HORAS_MAXIMAS)
    errores.push("Las horas invertidas deben ser mayores a 0 y no superar 999.99 con maximo dos decimales");
  return errores;
}

function TareaFormulario() {
  const navigate = useNavigate();
  const { usuario: usuarioSesion } = useOutletContext();
  const { id, idTarea } = useParams();
  const editar = idTarea !== undefined;
  const rutaListado = `/solicitudes/${id}/tareas`;
  const [datos, setDatos] = useState(datosIniciales);
  const [fechaOriginal, setFechaOriginal] = useState("");
  const [solicitud, setSolicitud] = useState(null);
  const [opciones, setOpciones] = useState(null);
  const [cargando, setCargando] = useState(true);
  const [guardando, setGuardando] = useState(false);
  const guardadoEnCurso = useRef(false);

  useEffect(() => {
    const controlador = new AbortController();
    const cargarFormulario = async () => {
      try {
        const [datosSolicitud, opcionesFormulario, tarea] = await Promise.all([
          getSolicitudById(id, controlador.signal),
          getOpcionesTarea(id, controlador.signal),
          editar ? getTarea(id, idTarea, controlador.signal) : Promise.resolve(null)
        ]);
        if (controlador.signal.aborted) return;
        setSolicitud(datosSolicitud);
        setOpciones(opcionesFormulario);
        if (tarea) {
          setFechaOriginal(tarea.fecha.slice(0, 10));
          setDatos({
            descripcion: tarea.descripcion,
            fecha: tarea.fecha.slice(0, 10),
            idUsuario: String(tarea.idUsuario),
            horasInvertidas: String(tarea.horasInvertidas)
          });
        } else {
          setDatos({
            ...datosIniciales,
            fecha: opcionesFormulario.fechaActual,
            idUsuario: String(usuarioSesion?.idUsuario ?? "")
          });
        }
      } catch (error) {
        if (controlador.signal.aborted) return;
        if (error.response?.status === 401) {
          logout();
          navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
          return;
        }
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudo cargar el formulario de la tarea",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
        if (!controlador.signal.aborted) navigate(rutaListado, { replace: true });
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    };
    cargarFormulario();
    return () => controlador.abort();
  }, [id, idTarea, editar, navigate, rutaListado, usuarioSesion]);

  const cambiarDato = (event) => {
    const { name, value } = event.target;
    setDatos((actuales) => ({ ...actuales, [name]: value }));
  };

  const guardarTarea = async (event) => {
    event.preventDefault();
    if (guardadoEnCurso.current || !opciones) return;
    guardadoEnCurso.current = true;
    setGuardando(true);
    try {
      const errores = validarDatos(datos, opciones, fechaOriginal);
      if (errores.length > 0) {
        await mostrarValidaciones(errores);
        return;
      }
      const entrada = {
        descripcion: datos.descripcion.trim(),
        fecha: datos.fecha,
        idUsuario: Number(datos.idUsuario),
        horasInvertidas: Number(datos.horasInvertidas)
      };
      const resultado = editar
        ? await updateTarea(id, idTarea, entrada)
        : await createTarea(id, entrada);
      navigate(rutaListado, { replace: true, state: { mensajeExito: resultado.mensaje } });
    } catch (error) {
      if (error.response?.status === 401) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }
      const errores = Object.values(error.response?.data?.errores ?? {}).flat();
      if (errores.length > 0) {
        await mostrarValidaciones(errores);
      } else {
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudo guardar la tarea",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
      }
      if (error.response?.status === 404) navigate(rutaListado, { replace: true });
    } finally {
      guardadoEnCurso.current = false;
      setGuardando(false);
    }
  };

  if (cargando || !opciones) {
    return (
      <div className="crud-page crud-loading">
        <div className="spinner-border text-success" role="status"><span className="visually-hidden">Cargando</span></div>
        <span>Cargando tarea...</span>
      </div>
    );
  }

  const tituloPanel = solicitud
    ? `Formulario Tarea - ${solicitud.consecutivoOficio}`
    : "Formulario Tarea";

  return (
    <form className="crud-page solicitudes-page" onSubmit={guardarTarea} noValidate>
      <ModuleHeader>
        <ActionButton icon="bi-arrow-left" round title="Volver al listado" disabled={guardando} onClick={() => navigate(rutaListado)} />
        <ActionButton icon="bi-floppy" round title="Guardar" type="submit" disabled={guardando} />
      </ModuleHeader>

      <ModulePanel title={tituloPanel}>
        <div className="solicitud-campos">
          <div className="solicitud-campo solicitud-campo-completo">
            <label htmlFor="descripcion" className="form-label crud-label">Descripcion de la tarea</label>
            <textarea id="descripcion" name="descripcion" className="form-control crud-input" rows="3"
              maxLength={DESCRIPCION_MAXIMA} value={datos.descripcion} onChange={cambiarDato}
              required disabled={guardando} />
          </div>

          <div className="solicitud-campo">
            <label htmlFor="fecha" className="form-label crud-label">Fecha</label>
            <input id="fecha" name="fecha" type="date" className="form-control crud-input"
              value={datos.fecha} onChange={cambiarDato}
              min={editar ? undefined : opciones.fechaActual} required disabled={guardando} />
          </div>

          <div className="solicitud-campo">
            <label htmlFor="idUsuario" className="form-label crud-label">Usuario</label>
            <select id="idUsuario" name="idUsuario" className="form-select crud-input"
              value={datos.idUsuario} onChange={cambiarDato} required disabled={guardando}>
              <option value="">-- Seleccione --</option>
              {opciones.usuarios.map((usuario) => (
                <option key={usuario.idUsuario} value={usuario.idUsuario}>{usuario.nombreCompleto}</option>
              ))}
            </select>
          </div>

          <div className="solicitud-campo">
            <label htmlFor="horasInvertidas" className="form-label crud-label">Horas invertidas</label>
            <input id="horasInvertidas" name="horasInvertidas" type="number" className="form-control crud-input"
              min={HORAS_MINIMAS} max={HORAS_MAXIMAS} step="0.01" inputMode="decimal"
              value={datos.horasInvertidas} onChange={cambiarDato} required disabled={guardando} />
          </div>
        </div>
      </ModulePanel>
    </form>
  );
}

export default TareaFormulario;