import { useEffect, useRef, useState } from "react";
import { useLocation, useNavigate, useParams } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import DataTable from "../../components/ui/DataTable";
import TablePagination from "../../components/ui/TablePagination";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getTareas, deleteTarea } from "../../services/tareaService";
import { getSolicitudById } from "../../services/solicitudService";
import { logout } from "../../services/authService";
import { formatearMonto } from "../Desgloses/desgloseUtils";
import "../../styles/solicitudes.css";

const TAMANO_PAGINA = 10;

function mostrarFecha(fecha) {
  if (!fecha) return "-";
  const [anio, mes, dia] = fecha.slice(0, 10).split("-");
  return `${dia}/${mes}/${anio}`;
}

function Tareas() {
  const { id } = useParams();
  const navigate = useNavigate();
  const location = useLocation();
  const [solicitud, setSolicitud] = useState(null);
  const [tareas, setTareas] = useState([]);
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
    getSolicitudById(id, controlador.signal)
      .then((datos) => setSolicitud(datos))
      .catch(() => setSolicitud(null));
    return () => controlador.abort();
  }, [id]);

  useEffect(() => {
    const controlador = new AbortController();
    const cargarTareas = async () => {
      setCargando(true);
      try {
        const resultado = await getTareas(id, pageNumber, controlador.signal);
        if (controlador.signal.aborted) return;
        const ultimaPagina = Math.max(1, resultado.totalPages ?? 0);
        if (pageNumber > ultimaPagina) {
          setPageNumber(ultimaPagina);
          return;
        }
        setTareas(resultado.items ?? []);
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
        setTareas([]);
        setTotalPages(0);
        setTotalCount(0);
        setErrorListado(true);
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudieron cargar las tareas",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
        if (error.response?.status === 404) navigate("/solicitudes", { replace: true });
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    };
    cargarTareas();
    return () => controlador.abort();
  }, [id, pageNumber, revision, navigate]);

  const eliminarTarea = async (tarea) => {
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
      const resultado = await deleteTarea(id, tarea.idTarea);
      await Swal.fire({ text: resultado.mensaje, icon: "success", confirmButtonText: "Aceptar" });
      setRevision((actual) => actual + 1);
    } catch (error) {
      if (error.response?.status === 401) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }
      await Swal.fire({
        text: error.response?.data?.mensaje ?? "No se pudo eliminar la tarea",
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
    { key: "fecha", header: "Fecha", width: "12%", render: (tarea) => mostrarFecha(tarea.fecha) },
    { key: "nombreUsuario", header: "Usuario", width: "20%" },
    { key: "descripcion", header: "Descripcion", width: "40%" },
    { key: "horasInvertidas", header: "Horas invertidas", width: "14%", render: (tarea) => formatearMonto(tarea.horasInvertidas) },
    {
      key: "acciones",
      header: "Acciones",
      width: "14%",
      render: (tarea) => (
        <div className="crud-row-actions">
          <ActionButton
            icon="bi-pencil-square"
            round
            title={`Editar tarea del ${mostrarFecha(tarea.fecha)}`}
            disabled={operando || cargando}
            onClick={() => navigate(`/solicitudes/${id}/tareas/editar/${tarea.idTarea}`)}
          />
          <ActionButton
            icon="bi-trash"
            round
            title={`Eliminar tarea del ${mostrarFecha(tarea.fecha)}`}
            disabled={operando || cargando}
            onClick={() => eliminarTarea(tarea)}
          />
        </div>
      )
    }
  ];

  const tituloPanel = solicitud
    ? `Tareas de ${solicitud.consecutivoOficio} - ${solicitud.titulo}`
    : "Informacion";

  return (
    <div className="crud-page solicitudes-page">
      <ModuleHeader title="Administracion de Tareas">
        <ActionButton icon="bi-arrow-left" round title="Volver a solicitudes" disabled={operando} onClick={() => navigate("/solicitudes")} />
        <ActionButton icon="bi-file-earmark-plus" disabled={operando || errorListado} onClick={() => navigate(`/solicitudes/${id}/tareas/nuevo`)}>
          Nuevo
        </ActionButton>
      </ModuleHeader>

      <ModulePanel title={tituloPanel}>
        {errorListado && (
          <div className="mb-3">
            <ActionButton icon="bi-arrow-clockwise" disabled={cargando} onClick={() => setRevision((actual) => actual + 1)}>
              Reintentar
            </ActionButton>
          </div>
        )}
        <DataTable
          columns={columns}
          rows={tareas}
          keyField="idTarea"
          loading={cargando}
          emptyMessage={errorListado ? "" : "No hay tareas registradas para esta solicitud"}
        />
        <TablePagination
          pageNumber={pageNumber}
          pageSize={TAMANO_PAGINA}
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

export default Tareas;