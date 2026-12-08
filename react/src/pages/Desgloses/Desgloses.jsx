import { useEffect, useRef, useState } from "react";
import { useLocation, useNavigate, useParams } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import DataTable from "../../components/ui/DataTable";
import TablePagination from "../../components/ui/TablePagination";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getDesgloses, deleteDesglose } from "../../services/desgloseService";
import { getSolicitudById } from "../../services/solicitudService";
import { logout } from "../../services/authService";
import { formatearMonto, nombreMes } from "./desgloseUtils";
import "../../styles/solicitudes.css";

const TAMANO_PAGINA = 10;

function Desgloses() {
  const { id } = useParams();
  const navigate = useNavigate();
  const location = useLocation();
  const [solicitud, setSolicitud] = useState(null);
  const [desgloses, setDesgloses] = useState([]);
  const [pageNumber, setPageNumber] = useState(1);
  const [totalPages, setTotalPages] = useState(0);
  const [totalCount, setTotalCount] = useState(0);
  const [cargando, setCargando] = useState(true);
  const [operando, setOperando] = useState(false);
  const [errorListado, setErrorListado] = useState(false);
  const [revision, setRevision] = useState(0);
  const operacionEnCurso = useRef(false);
  const notificacionMostrada = useRef(null);

  const cerrarSesion = () => {
    logout();
    navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
  };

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
      .catch(() => {
        // El listado de desgloses informa los errores; aquí solo se omite el encabezado.
      });
    return () => controlador.abort();
  }, [id]);

  useEffect(() => {
    const controlador = new AbortController();
    const cargarDesgloses = async () => {
      setCargando(true);
      try {
        const resultado = await getDesgloses(id, pageNumber, controlador.signal);
        if (controlador.signal.aborted) return;
        const ultimaPagina = Math.max(1, resultado.totalPages ?? 0);
        if (pageNumber > ultimaPagina) {
          setPageNumber(ultimaPagina);
          return;
        }
        setDesgloses(resultado.items ?? []);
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
        setDesgloses([]);
        setTotalPages(0);
        setTotalCount(0);
        setErrorListado(true);
        await Swal.fire({
          text: error.response?.data?.mensaje ?? "No se pudieron cargar los desgloses.",
          icon: "error",
          confirmButtonText: "Aceptar"
        });
        if (error.response?.status === 404) navigate("/solicitudes", { replace: true });
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    };
    cargarDesgloses();
    return () => controlador.abort();
  }, [id, pageNumber, revision, navigate]);

  const eliminarDesglose = async (desglose) => {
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
      const resultado = await deleteDesglose(id, desglose.mes, desglose.anio);
      await Swal.fire({ text: resultado.mensaje, icon: "success", confirmButtonText: "Aceptar" });
      setRevision((actual) => actual + 1);
    } catch (error) {
      if (error.response?.status === 401) {
        cerrarSesion();
        return;
      }
      await Swal.fire({
        text: error.response?.data?.mensaje ?? "No se pudo eliminar el desglose.",
        icon: "error",
        confirmButtonText: "Aceptar"
      });
      if (error.response?.status === 404) setRevision((actual) => actual + 1);
    } finally {
      operacionEnCurso.current = false;
      setOperando(false);
    }
  };

  const descripcion = (desglose) => `${nombreMes(desglose.mes)} ${desglose.anio}`;

  const columns = [
    { key: "mes", header: "Mes", width: "11%", render: (desglose) => nombreMes(desglose.mes) },
    { key: "anio", header: "Año", width: "7%" },
    { key: "horas", header: "Horas", width: "8%", render: (desglose) => formatearMonto(desglose.horas) },
    { key: "monto", header: "Monto", width: "13%", render: (desglose) => formatearMonto(desglose.monto) },
    { key: "iva", header: "IVA", width: "11%", render: (desglose) => formatearMonto(desglose.iva) },
    { key: "total", header: "Total", width: "13%", render: (desglose) => formatearMonto(desglose.total) },
    { key: "porcentajeCobro", header: "% cobro", width: "8%", render: (desglose) => `${formatearMonto(desglose.porcentajeCobro)}%` },
    { key: "observaciones", header: "Observaciones", width: "17%", render: (desglose) => desglose.observaciones || "-" },
    {
      key: "acciones",
      header: "Acciones",
      width: "12%",
      render: (desglose) => (
        <div className="crud-row-actions">
          <ActionButton
            icon="bi-pencil-square"
            round
            title={`Editar desglose de ${descripcion(desglose)}`}
            disabled={operando || cargando}
            onClick={() => navigate(`/solicitudes/${id}/desgloses/editar/${desglose.mes}/${desglose.anio}`)}
          />
          <ActionButton
            icon="bi-trash"
            round
            title={`Eliminar desglose de ${descripcion(desglose)}`}
            disabled={operando || cargando}
            onClick={() => eliminarDesglose(desglose)}
          />
        </div>
      )
    }
  ];

  const tituloPanel = solicitud
    ? `Desgloses de ${solicitud.consecutivoOficio} - ${solicitud.titulo}`
    : "Información";

  return (
    <div className="crud-page solicitudes-page">
      <ModuleHeader title="Administración de Desgloses">
        <ActionButton icon="bi-arrow-left" round title="Volver a solicitudes" disabled={operando} onClick={() => navigate("/solicitudes")} />
        <ActionButton icon="bi-file-earmark-plus" disabled={operando || errorListado} onClick={() => navigate(`/solicitudes/${id}/desgloses/nuevo`)}>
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
          rows={desgloses.map((desglose) => ({ ...desglose, clave: `${desglose.anio}-${desglose.mes}` }))}
          keyField="clave"
          loading={cargando}
          emptyMessage={errorListado ? "" : "No hay desgloses registrados para esta solicitud."}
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

export default Desgloses;
