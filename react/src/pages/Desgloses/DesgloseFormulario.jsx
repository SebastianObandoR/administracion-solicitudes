import { useEffect, useRef, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { createDesglose, getDesglose, updateDesglose } from "../../services/desgloseService";
import { getSolicitudById } from "../../services/solicitudService";
import { logout } from "../../services/authService";
import {
  HORAS_MAXIMAS,
  MESES,
  MONTO_MAXIMO,
  OBSERVACIONES_MAXIMAS,
  calcularIva,
  formatearMonto,
  mostrarValidaciones
} from "./desgloseUtils";
import "../../styles/solicitudes.css";

const datosIniciales = {
  mes: "",
  anio: String(new Date().getFullYear()),
  horas: "",
  monto: "",
  porcentajeCobro: "",
  observaciones: ""
};

const DECIMAL_VALIDO = /^\d+(\.\d{1,2})?$/;

function validarDecimal(valor, maximo, mensajeRequerido, mensajeRango, errores) {
  const texto = String(valor).trim();
  if (!texto) errores.push(mensajeRequerido);
  else if (!DECIMAL_VALIDO.test(texto) || Number(texto) > maximo) errores.push(mensajeRango);
}

function validarDatos(datos) {
  const errores = [];
  if (!datos.mes) errores.push("El mes es requerido.");
  const anio = Number(datos.anio);
  if (!String(datos.anio).trim()) errores.push("El año es requerido.");
  else if (!Number.isInteger(anio) || anio < 1 || anio > 9999) errores.push("El año debe estar entre 1 y 9999.");
  validarDecimal(datos.horas, HORAS_MAXIMAS, "Las horas son requeridas.",
    `Las horas deben estar entre 0 y ${HORAS_MAXIMAS}, con máximo dos decimales.`, errores);
  validarDecimal(datos.monto, MONTO_MAXIMO, "El monto es requerido.",
    `El monto debe estar entre 0 y ${MONTO_MAXIMO}, con máximo dos decimales.`, errores);
  validarDecimal(datos.porcentajeCobro, 100, "El porcentaje de cobro es requerido.",
    "El porcentaje de cobro debe estar entre 0 y 100, con máximo dos decimales.", errores);
  if (datos.observaciones.trim().length > OBSERVACIONES_MAXIMAS)
    errores.push(`Las observaciones no pueden superar los ${OBSERVACIONES_MAXIMAS} caracteres.`);
  return errores;
}

function DesgloseFormulario() {
  const navigate = useNavigate();
  const { id, mes, anio } = useParams();
  const editar = mes !== undefined && anio !== undefined;
  const rutaListado = `/solicitudes/${id}/desgloses`;
  const [datos, setDatos] = useState(datosIniciales);
  const [solicitud, setSolicitud] = useState(null);
  const [cargando, setCargando] = useState(true);
  const [guardando, setGuardando] = useState(false);
  const guardadoEnCurso = useRef(false);

  useEffect(() => {
    const controlador = new AbortController();
    const cargarFormulario = async () => {
      try {
        const [datosSolicitud, desglose] = await Promise.all([
          getSolicitudById(id, controlador.signal),
          editar ? getDesglose(id, mes, anio, controlador.signal) : Promise.resolve(null)
        ]);
        if (controlador.signal.aborted) return;
        setSolicitud(datosSolicitud);
        if (desglose) {
          setDatos({
            mes: String(desglose.mes),
            anio: String(desglose.anio),
            horas: String(desglose.horas),
            monto: String(desglose.monto),
            porcentajeCobro: String(desglose.porcentajeCobro),
            observaciones: desglose.observaciones ?? ""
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
          text: error.response?.data?.mensaje ?? "No se pudo cargar el formulario del desglose.",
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
  }, [id, mes, anio, editar, navigate, rutaListado]);

  const cambiarDato = (event) => {
    const { name, value } = event.target;
    setDatos((actuales) => ({ ...actuales, [name]: value }));
  };

  const guardarDesglose = async (event) => {
    event.preventDefault();
    if (guardadoEnCurso.current) return;
    guardadoEnCurso.current = true;
    setGuardando(true);
    try {
      const errores = validarDatos(datos);
      if (errores.length > 0) {
        await mostrarValidaciones(errores);
        return;
      }
      const entrada = {
        mes: Number(datos.mes),
        anio: Number(datos.anio),
        horas: Number(datos.horas),
        monto: Number(datos.monto),
        porcentajeCobro: Number(datos.porcentajeCobro),
        observaciones: datos.observaciones.trim() || null
      };
      const resultado = editar
        ? await updateDesglose(id, mes, anio, entrada)
        : await createDesglose(id, entrada);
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
          text: error.response?.data?.mensaje ?? "No se pudo guardar el desglose.",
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

  if (cargando) {
    return (
      <div className="crud-page crud-loading">
        <div className="spinner-border text-success" role="status"><span className="visually-hidden">Cargando</span></div>
        <span>Cargando desglose...</span>
      </div>
    );
  }

  const iva = calcularIva(datos.monto);
  const montoNumerico = Number(datos.monto);
  const total = Number.isFinite(montoNumerico) && montoNumerico >= 0 ? montoNumerico + iva : 0;
  const tituloPanel = solicitud
    ? `Desglose de ${solicitud.consecutivoOficio} - ${solicitud.titulo}`
    : "Formulario Desglose";

  const campoNumerico = (nombre, etiqueta, maximo) => (
    <div className="solicitud-campo">
      <label htmlFor={nombre} className="form-label crud-label">{etiqueta}</label>
      <input id={nombre} name={nombre} className="form-control crud-input" type="number"
        min="0" max={maximo} step="0.01" inputMode="decimal"
        value={datos[nombre]} onChange={cambiarDato} required disabled={guardando} />
    </div>
  );

  return (
    <form className="crud-page solicitudes-page" onSubmit={guardarDesglose} noValidate>
      <ModuleHeader>
        <ActionButton icon="bi-arrow-left" round title="Volver al listado" disabled={guardando} onClick={() => navigate(rutaListado)} />
        <ActionButton icon="bi-floppy" round title="Guardar" type="submit" disabled={guardando} />
      </ModuleHeader>

      <ModulePanel title={tituloPanel}>
        <div className="solicitud-campos">
          <div className="solicitud-campo">
            <label htmlFor="mes" className="form-label crud-label">Mes</label>
            <select id="mes" name="mes" className="form-select crud-input"
              value={datos.mes} onChange={cambiarDato} required disabled={guardando}>
              <option value="">-- Seleccione --</option>
              {MESES.map((nombre, indice) => (
                <option key={nombre} value={indice + 1}>{nombre}</option>
              ))}
            </select>
          </div>

          <div className="solicitud-campo">
            <label htmlFor="anio" className="form-label crud-label">Año</label>
            <input id="anio" name="anio" className="form-control crud-input" type="number"
              min="1" max="9999" step="1" value={datos.anio} onChange={cambiarDato} required disabled={guardando} />
          </div>

          {campoNumerico("horas", "Horas", HORAS_MAXIMAS)}
          {campoNumerico("monto", "Monto", MONTO_MAXIMO)}

          <div className="solicitud-campo">
            <label htmlFor="iva" className="form-label crud-label">IVA (13% del monto)</label>
            <input id="iva" className="form-control crud-input" type="text" value={formatearMonto(iva)} readOnly tabIndex={-1} />
          </div>

          <div className="solicitud-campo">
            <label htmlFor="total" className="form-label crud-label">Total (monto + IVA)</label>
            <input id="total" className="form-control crud-input" type="text" value={formatearMonto(total)} readOnly tabIndex={-1} />
          </div>

          {campoNumerico("porcentajeCobro", "Porcentaje de cobro", 100)}

          <div className="solicitud-campo solicitud-campo-completo">
            <label htmlFor="observaciones" className="form-label crud-label">Observaciones</label>
            <textarea id="observaciones" name="observaciones" className="form-control crud-input" rows="3"
              maxLength={OBSERVACIONES_MAXIMAS} value={datos.observaciones} onChange={cambiarDato} disabled={guardando} />
          </div>
        </div>
      </ModulePanel>
    </form>
  );
}

export default DesgloseFormulario;
