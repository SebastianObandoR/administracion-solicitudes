import { useEffect, useRef, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getSolicitudById, getOpcionesSolicitud, createSolicitud, updateSolicitud } from "../../services/solicitudService";
import { logout } from "../../services/authService";
import "../../styles/solicitudes.css";

const datosIniciales = {
  consecutivoOficio: "", titulo: "", descripcion: "", observaciones: "",
  documentoInicio: "", documentoRespuesta: "", idRepresentante: "", idEstado: "",
  fechaIngreso: "", fechaRespuesta: "", fechaInicio: ""
};

function validarDatos(datos, editar, opciones) {
  const errores = [];
  if (!editar && !datos.consecutivoOficio.trim()) errores.push("El consecutivo de oficio es requerido");
  if (!datos.titulo.trim()) errores.push("El titulo es requerido");
  if (!datos.idRepresentante) errores.push("El representante es requerido");
  if (editar && !datos.idEstado) errores.push("El estado es requerido");
  if (!datos.fechaIngreso) errores.push("La fecha de ingreso es requerida");

  const campos = [
    ["consecutivoOficio", "El consecutivo de oficio", 50], ["titulo", "El título", 300],
    ["descripcion", "La descripción", 1000], ["observaciones", "Las observaciones", 1000],
    ["documentoInicio", "El documento de inicio", 500], ["documentoRespuesta", "El documento de respuesta", 500]
  ];
  campos.forEach(([campo, etiqueta, limite]) => {
    if (datos[campo].length > limite) errores.push(`${etiqueta} no puede superar los ${limite} caracteres.`);
  });
  [
    ["fechaIngreso", "La fecha de ingreso", false],
    ["fechaRespuesta", "La fecha de respuesta", false],
    ["fechaInicio", "La fecha de inicio", true]
  ].forEach(([campo, etiqueta, admiteFutura]) => {
    const fecha = datos[campo];
    if (!fecha) return;
    if (fecha < opciones.fechaMinima || fecha > opciones.fechaMaxima) {
      errores.push(`${etiqueta} debe estar entre el 01/01/2026 y el 31/12/2100.`);
    } else if (!admiteFutura && fecha > opciones.fechaActual) {
      errores.push(`${etiqueta} no puede ser futura.`);
    }
  });
  if (datos.fechaIngreso && datos.fechaRespuesta && datos.fechaRespuesta < datos.fechaIngreso)
    errores.push("La fecha de respuesta no puede ser anterior a la fecha de ingreso.");
  if (datos.fechaIngreso && datos.fechaInicio && datos.fechaInicio < datos.fechaIngreso)
    errores.push("La fecha de inicio no puede ser anterior a la fecha de ingreso.");
  return errores;
}

function mostrarValidaciones(mensajes) {
  const contenido = document.createElement("div");
  contenido.className = "solicitud-validaciones";
  const descripcion = document.createElement("p");
  descripcion.textContent = "Corrija los siguientes errores:";
  contenido.appendChild(descripcion);
  const lista = document.createElement("ul");
  mensajes.forEach((mensaje) => {
    const elemento = document.createElement("li");
    elemento.textContent = mensaje;
    lista.appendChild(elemento);
  });
  contenido.appendChild(lista);
  return Swal.fire({
    title: "Revise los datos ingresados",
    html: contenido,
    icon: "warning",
    confirmButtonText: "Aceptar",
    confirmButtonColor: "#2d7a78"
  });
}

function SolicitudFormulario() {
  const navigate = useNavigate();
  const { id } = useParams();
  const editar = Boolean(id);
  const [datos, setDatos] = useState(datosIniciales);
  const [opciones, setOpciones] = useState(null);
  const [cargando, setCargando] = useState(true);
  const [guardando, setGuardando] = useState(false);
  const guardadoEnCurso = useRef(false);

  useEffect(() => {
    const controlador = new AbortController();
    const cargarFormulario = async () => {
      try {
        const [opcionesFormulario, solicitud] = await Promise.all([
          getOpcionesSolicitud(controlador.signal),
          editar ? getSolicitudById(id, controlador.signal) : Promise.resolve(null)
        ]);
        if (controlador.signal.aborted) return;
        setOpciones(opcionesFormulario);
        if (solicitud) {
          setDatos({
            consecutivoOficio: solicitud.consecutivoOficio,
            titulo: solicitud.titulo,
            descripcion: solicitud.descripcion ?? "",
            observaciones: solicitud.observaciones ?? "",
            documentoInicio: solicitud.documentoInicio ?? "",
            documentoRespuesta: solicitud.documentoRespuesta ?? "",
            idRepresentante: String(solicitud.idRepresentante),
            idEstado: String(solicitud.idEstado),
            fechaIngreso: solicitud.fechaIngreso.slice(0, 10),
            fechaRespuesta: solicitud.fechaRespuesta?.slice(0, 10) ?? "",
            fechaInicio: solicitud.fechaInicio?.slice(0, 10) ?? ""
          });
        } else {
          setDatos({ ...datosIniciales, idEstado: String(opcionesFormulario.idEstadoNueva) });
        }
      } catch (error) {
        if (controlador.signal.aborted) return;
        if (error.response?.status === 401) {
          logout();
          navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
          return;
        }
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudo cargar el formulario de la solicitud.",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
        if (!controlador.signal.aborted) navigate("/solicitudes", { replace: true });
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    };
    cargarFormulario();
    return () => controlador.abort();
  }, [id, editar, navigate]);

  const cambiarDato = (event) => {
    const { name, value } = event.target;
    setDatos((actuales) => ({ ...actuales, [name]: value }));
  };

  const guardarSolicitud = async (event) => {
    event.preventDefault();
    if (guardadoEnCurso.current || !opciones) return;
    guardadoEnCurso.current = true;
    setGuardando(true);
    try {
      const errores = validarDatos(datos, editar, opciones);
      if (errores.length > 0) {
        await mostrarValidaciones(errores);
        return;
      }
      const entrada = {
        consecutivoOficio: datos.consecutivoOficio.trim(),
        titulo: datos.titulo.trim(),
        descripcion: datos.descripcion || null,
        observaciones: datos.observaciones || null,
        documentoInicio: datos.documentoInicio || null,
        documentoRespuesta: datos.documentoRespuesta || null,
        idRepresentante: Number(datos.idRepresentante),
        idEstado: Number(datos.idEstado),
        fechaIngreso: datos.fechaIngreso,
        fechaRespuesta: datos.fechaRespuesta || null,
        fechaInicio: datos.fechaInicio || null
      };
      const resultado = editar ? await updateSolicitud(id, entrada) : await createSolicitud(entrada);
      navigate("/solicitudes", { replace: true, state: { mensajeExito: resultado.mensaje } });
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
          text: error.response?.data?.mensaje ?? "No se pudo guardar la solicitud.",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
      }
      if (error.response?.status === 404) navigate("/solicitudes", { replace: true });
    } finally {
      guardadoEnCurso.current = false;
      setGuardando(false);
    }
  };

  if (cargando || !opciones) {
    return (
      <div className="crud-page crud-loading">
        <div className="spinner-border text-success" role="status"><span className="visually-hidden">Cargando</span></div>
        <span>Cargando solicitud...</span>
      </div>
    );
  }

  const camposTexto = [
    { nombre: "consecutivoOficio", etiqueta: "Consecutivo de oficio", limite: 50, obligatorio: !editar, soloLectura: editar },
    { nombre: "titulo", etiqueta: "Título", limite: 300, obligatorio: true },
    { nombre: "documentoInicio", etiqueta: "Documento de inicio", limite: 500 },
    { nombre: "documentoRespuesta", etiqueta: "Documento de respuesta", limite: 500 }
  ];

  return (
    <form className="crud-page solicitudes-page" onSubmit={guardarSolicitud} noValidate>
      <ModuleHeader>
        <ActionButton icon="bi-arrow-left" round title="Volver al listado" disabled={guardando} onClick={() => navigate("/solicitudes")} />
        <ActionButton icon="bi-floppy" round title="Guardar" type="submit" disabled={guardando} />
      </ModuleHeader>

      <ModulePanel title="Formulario Solicitud">
        <div className="solicitud-campos">
          {camposTexto.slice(0, 2).map((campo) => (
            <div className="solicitud-campo" key={campo.nombre}>
              <label htmlFor={campo.nombre} className="form-label crud-label">{campo.etiqueta}</label>
              <input
                id={campo.nombre}
                name={campo.nombre}
                className="form-control crud-input"
                type="text"
                value={datos[campo.nombre]}
                onChange={cambiarDato}
                maxLength={campo.limite}
                required={campo.obligatorio}
                readOnly={campo.soloLectura}
                disabled={guardando}
                autoComplete="off"
              />
            </div>
          ))}

          <div className="solicitud-campo">
            <label htmlFor="idRepresentante" className="form-label crud-label">Representante</label>
            <select id="idRepresentante" name="idRepresentante" className="form-select crud-input"
              value={datos.idRepresentante} onChange={cambiarDato} required disabled={guardando}>
              <option value="">-- Seleccione --</option>
              {opciones.representantes.map((representante) => (
                <option key={representante.idRepresentante} value={representante.idRepresentante}>{representante.nombre}</option>
              ))}
            </select>
          </div>

          <div className="solicitud-campo">
            <label htmlFor="idEstado" className="form-label crud-label">Estado</label>
            <select id="idEstado" name="idEstado" className="form-select crud-input"
              value={datos.idEstado} onChange={cambiarDato} required disabled={!editar || guardando}>
              {opciones.estados.map((estado) => (
                <option key={estado.idEstado} value={estado.idEstado}>{estado.nombre}</option>
              ))}
            </select>
          </div>

          <div className="solicitud-campo solicitud-campo-completo solicitud-fecha-ingreso">
            <label htmlFor="fechaIngreso" className="form-label crud-label">Fecha de ingreso</label>
            <input id="fechaIngreso" name="fechaIngreso" type="date" className="form-control crud-input"
              value={datos.fechaIngreso} onChange={cambiarDato} min={opciones.fechaMinima}
              max={opciones.fechaActual} required disabled={guardando} />
          </div>

          {[
            { nombre: "fechaInicio", etiqueta: "Fecha de inicio", maxima: opciones.fechaMaxima },
            { nombre: "fechaRespuesta", etiqueta: "Fecha de respuesta", maxima: opciones.fechaActual }
          ].map((campo) => (
            <div className="solicitud-campo" key={campo.nombre}>
              <label htmlFor={campo.nombre} className="form-label crud-label">{campo.etiqueta}</label>
              <input id={campo.nombre} name={campo.nombre} type="date" className="form-control crud-input"
                value={datos[campo.nombre]} onChange={cambiarDato} min={opciones.fechaMinima}
                max={campo.maxima} disabled={guardando} />
            </div>
          ))}

          {camposTexto.slice(2).map((campo) => (
            <div className="solicitud-campo" key={campo.nombre}>
              <label htmlFor={campo.nombre} className="form-label crud-label">{campo.etiqueta}</label>
              <input id={campo.nombre} name={campo.nombre} type="text" className="form-control crud-input"
                value={datos[campo.nombre]} onChange={cambiarDato} maxLength={campo.limite}
                disabled={guardando} autoComplete="off" />
            </div>
          ))}

          {[
            { nombre: "descripcion", etiqueta: "Descripción", filas: 3 },
            { nombre: "observaciones", etiqueta: "Observaciones", filas: 2 }
          ].map((campo) => (
            <div className="solicitud-campo solicitud-campo-completo" key={campo.nombre}>
              <label htmlFor={campo.nombre} className="form-label crud-label">{campo.etiqueta}</label>
              <textarea id={campo.nombre} name={campo.nombre} className="form-control crud-input"
                value={datos[campo.nombre]} onChange={cambiarDato} maxLength={1000}
                rows={campo.filas} disabled={guardando} />
            </div>
          ))}
        </div>
      </ModulePanel>
    </form>
  );
}

export default SolicitudFormulario;
