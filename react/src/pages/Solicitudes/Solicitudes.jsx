import { useEffect, useRef, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import DataTable from "../../components/ui/DataTable";
import TablePagination from "../../components/ui/TablePagination";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getSolicitudes, deleteSolicitud } from "../../services/solicitudService";
import { logout } from "../../services/authService";
import "../../styles/solicitudes.css";

const clasesSemaforo = {
  nueva: "fila-al-dia",
  venceHoy: "fila-vence-hoy",
  vencida: "fila-vencida",
  sinAlerta: "fila-sin-color"
};

function mostrarFecha(fecha) {
  if (!fecha) return "-";
  const [anio, mes, dia] = fecha.slice(0, 10).split("-");
  return `${dia}/${mes}/${anio}`;
}

function Solicitudes() {
  const navigate = useNavigate();
  const location = useLocation();
  const [solicitudes, setSolicitudes] = useState([]);
  const [pageNumber, setPageNumber] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [totalCount, setTotalCount] = useState(0);
  const [cargando, setCargando] = useState(true);
  const [operando, setOperando] = useState(false);
  const [errorListado, setErrorListado] = useState(false);
  const [revision, setRevision] = useState(0);
  const operacionEnCurso = useRef(false);
  const notificacionMostrada = useRef(null);

  useEffect(() => {
    if (!location.state?.mensajeExito || notificacionMostrada.current === location.key) return;
    notificacionMostrada.current = location.key;
    const mensaje = location.state.mensajeExito;
    navigate(location.pathname, { replace: true, state: null });
    Swal.fire({ text: mensaje, icon: "success", confirmButtonText: "Aceptar" });
  }, [location.key, location.pathname, location.state, navigate]);

  useEffect(() => {
    const controlador = new AbortController();
    const cargarSolicitudes = async () => {
      setCargando(true);
      try {
        const resultado = await getSolicitudes(pageNumber, controlador.signal);
        if (controlador.signal.aborted) return;
        const ultimaPagina = Math.max(1, resultado.totalPages ?? 0);
        if (pageNumber > ultimaPagina) {
          setPageNumber(ultimaPagina);
          return;
        }
        setSolicitudes(resultado.items ?? []);
        setTotalPages(resultado.totalPages ?? 0);
        setTotalCount(resultado.totalCount ?? 0);
        setErrorListado(false);
      } catch (error) {
        if (controlador.signal.aborted) return;
        if (error.response?.status === 401) {
          logout();
          navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
          return;
        }
        setSolicitudes([]);
        setTotalPages(0);
        setTotalCount(0);
        setErrorListado(true);
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudieron cargar las solicitudes.",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    };
    cargarSolicitudes();
    return () => controlador.abort();
  }, [pageNumber, revision, navigate]);

  const eliminarSolicitud = async (solicitud) => {
    if (operacionEnCurso.current || cargando) return;
    operacionEnCurso.current = true;
    setOperando(true);
    try {
      const confirmacion = await Swal.fire({
        title: "Confirmar eliminacion",
        text: "¿Realmente desea eliminar el elemento seleccionado?",
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: "Si",
        cancelButtonText: "No"
      });
      if (!confirmacion.isConfirmed) return;
      const resultado = await deleteSolicitud(solicitud.idSolicitud);
      await Swal.fire({ text: resultado.mensaje, icon: "success", confirmButtonText: "Aceptar" });
      setRevision((actual) => actual + 1);
    } catch (error) {
      if (error.response?.status === 401) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }
      await Swal.fire({
        text: error.response?.data?.mensaje ?? "No se pudo eliminar la solicitud.",
        icon: "error",
        confirmButtonText: "Aceptar"
      });
      if (error.response?.status === 404) setRevision((actual) => actual + 1);
    } finally {
      operacionEnCurso.current = false;
      setOperando(false);
    }
  };

  const columns = [
    { key: "consecutivoOficio", header: "Consecutivo", width: "12%" },
    { key: "titulo", header: "Título", width: "16%" },
    { key: "nombreRepresentante", header: "Representante", width: "15%" },
    { key: "nombreEstado", header: "Estado", width: "10%" },
    { key: "fechaIngreso", header: "Fecha ingreso", width: "11%", render: (solicitud) => mostrarFecha(solicitud.fechaIngreso) },
    { key: "fechaRespuesta", header: "Fecha respuesta", width: "11%", render: (solicitud) => mostrarFecha(solicitud.fechaRespuesta) },
    {
      key: "acciones",
      header: "Acciones",
      width: "25%",
      render: (solicitud) => (
        <div className="crud-row-actions">
          <ActionButton
            icon="bi-list-check"
            round
            title={`Desglose de ${solicitud.consecutivoOficio}`}
            disabled={operando || cargando}
            onClick={() => navigate(`/solicitudes/${solicitud.idSolicitud}/desgloses`)}
          />
          <ActionButton
            icon="bi-clipboard-check"
            round
            title={`Tareas de ${solicitud.consecutivoOficio}`}
            disabled={operando || cargando}
            onClick={() => navigate(`/solicitudes/${solicitud.idSolicitud}/tareas`)}
          />
          <ActionButton
            icon="bi-pencil-square"
            round
            title={`Editar ${solicitud.consecutivoOficio}`}
            disabled={operando || cargando}
            onClick={() => navigate(`/solicitudes/editar/${solicitud.idSolicitud}`)}
          />
          <ActionButton
            icon="bi-trash"
            round
            title={`Eliminar ${solicitud.consecutivoOficio}`}
            disabled={operando || cargando}
            onClick={() => eliminarSolicitud(solicitud)}
          />
        </div>
      )
    }
  ];

  return (
    <div className="crud-page solicitudes-page">
      <ModuleHeader title="Administración de Solicitudes">
        <ActionButton icon="bi-file-earmark-plus" disabled={operando} onClick={() => navigate("/solicitudes/nuevo")}>
          Nuevo
        </ActionButton>
      </ModuleHeader>

      <ModulePanel title="Información">
        {errorListado && (
          <div className="mb-3">
            <ActionButton icon="bi-arrow-clockwise" disabled={cargando} onClick={() => setRevision((actual) => actual + 1)}>
              Reintentar
            </ActionButton>
          </div>
        )}
        <DataTable
          columns={columns}
          rows={solicitudes}
          keyField="idSolicitud"
          loading={cargando}
          rowClassName={(solicitud) => clasesSemaforo[solicitud.semaforo] ?? "fila-sin-color"}
          emptyMessage={errorListado ? "" : "No hay solicitudes registradas."}
        />
        <TablePagination
          pageNumber={pageNumber}
          pageSize={5}
          totalCount={totalCount}
          totalPages={totalPages}
          onPageChange={setPageNumber}
          showRecordCount={false}
          showPageSizeSelector={false}
          disabled={cargando || operando || errorListado}
        />
      </ModulePanel>
    </div>
  );
}

export default Solicitudes;