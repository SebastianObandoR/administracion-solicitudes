import { useEffect, useRef, useState } from "react";
import { useLocation, useNavigate, useOutletContext } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import DataTable from "../../components/ui/DataTable";
import TablePagination from "../../components/ui/TablePagination";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getUsuarios, deleteUsuario, updateEstadoUsuario } from "../../services/usuarioService";
import { logout } from "../../services/authService";
import "../../styles/usuarios.css";

const CANTIDAD_POR_PAGINA = 10;

const estadosUsuario = [
  { valor: 1, nombre: "Activo" },
  { valor: 2, nombre: "Inactivo" },
  { valor: 3, nombre: "Bloqueado" }
];

function Usuarios() {
  const navigate = useNavigate();
  const location = useLocation();
  const { usuario: usuarioSesion } = useOutletContext();
  const [usuarios, setUsuarios] = useState([]);
  const [pageNumber, setPageNumber] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [cargando, setCargando] = useState(true);
  const [operando, setOperando] = useState(false);
  const [estadoPendiente, setEstadoPendiente] = useState(null);
  const [errorListado, setErrorListado] = useState(false);
  const [revision, setRevision] = useState(0);
  const operacionEnCurso = useRef(false);
  const notificacionMostrada = useRef(null);

  useEffect(() => {
    const mensajeExito = location.state?.mensajeExito;

    if (!mensajeExito || notificacionMostrada.current === location.key) return;

    notificacionMostrada.current = location.key;
    navigate(location.pathname, { replace: true, state: null });

    Swal.fire({
      icon: "success",
      title: "Operación realizada",
      text: mensajeExito,
      confirmButtonText: "Aceptar",
      confirmButtonColor: "#287d7b"
    });
  }, [location.key, location.pathname, location.state, navigate]);

  useEffect(() => {
    const controlador = new AbortController();

    const cargarUsuarios = async () => {
      setCargando(true);

      try {
        const resultado = await getUsuarios(pageNumber, CANTIDAD_POR_PAGINA, controlador.signal);
        if (controlador.signal.aborted) return;

        const ultimaPagina = Math.max(1, resultado.totalPages ?? 0);

        if (pageNumber > ultimaPagina) {
          setPageNumber(ultimaPagina);
          return;
        }

        setUsuarios(resultado.items ?? []);
        setTotalCount(resultado.totalCount ?? 0);
        setTotalPages(resultado.totalPages ?? 0);
        setErrorListado(false);
      } catch (error) {
        if (controlador.signal.aborted) return;

        if (error.response?.status === 401) {
          logout();
          navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
          return;
        }

        setUsuarios([]);
        setTotalCount(0);
        setTotalPages(0);
        setErrorListado(true);

        await Swal.fire({
          icon: "error",
          title: "Error",
          text: error.response?.data?.mensaje ?? "No se pudo cargar el listado de usuarios.",
          confirmButtonText: "Aceptar",
          confirmButtonColor: "#287d7b"
        });
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    };

    cargarUsuarios();
    return () => controlador.abort();
  }, [pageNumber, revision, navigate]);

  const manejarErrorOperacion = async (error) => {
    if (error.response?.status === 401) {
      logout();
      navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
      return;
    }

    await Swal.fire({
      icon: error.response?.status === 400 ? "warning" : "error",
      title: error.response?.status === 400 ? "Validación" : "Error",
      text: error.response?.data?.mensaje ?? "No se pudo completar la operación de usuarios.",
      confirmButtonText: "Aceptar",
      confirmButtonColor: "#287d7b"
    });

    if (error.response?.status === 404) setRevision((actual) => actual + 1);
  };

  const mostrarExito = async (mensaje) => {
    await Swal.fire({
      icon: "success",
      title: "Operación realizada",
      text: mensaje,
      confirmButtonText: "Aceptar",
      confirmButtonColor: "#287d7b"
    });
  };

  const eliminarUsuario = async (usuario) => {
    if (operacionEnCurso.current || cargando) return;
    operacionEnCurso.current = true;
    setOperando(true);

    try {
      const confirmacion = await Swal.fire({
        title: "Confirmar eliminación",
        text: "¿Realmente desea eliminar el elemento seleccionado?",
        icon: "warning",
        showCancelButton: true,
        confirmButtonText: "Sí",
        cancelButtonText: "No",
        confirmButtonColor: "#287d7b",
        cancelButtonColor: "#6c757d",
        focusCancel: true
      });

      if (!confirmacion.isConfirmed) return;

      const respuesta = await deleteUsuario(usuario.idUsuario);
      await mostrarExito(respuesta.mensaje);

      if (Number(usuarioSesion.idUsuario) === usuario.idUsuario) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }

      setRevision((actual) => actual + 1);
    } catch (error) {
      await manejarErrorOperacion(error);
    } finally {
      operacionEnCurso.current = false;
      setOperando(false);
    }
  };

  const cambiarEstado = async (usuario, nuevoEstado) => {
    if (operacionEnCurso.current || cargando || usuario.estado === nuevoEstado) return;
    operacionEnCurso.current = true;
    setOperando(true);
    setEstadoPendiente({ idUsuario: usuario.idUsuario, estado: nuevoEstado });

    try {
      const confirmacion = await Swal.fire({
        title: "Confirmar cambio",
        text: "¿Desea cambiar el estado del usuario?",
        icon: "question",
        showCancelButton: true,
        confirmButtonText: "Si",
        cancelButtonText: "No"
      });

      if (!confirmacion.isConfirmed) return;

      const respuesta = await updateEstadoUsuario(usuario.idUsuario, nuevoEstado);

      setUsuarios((actuales) => actuales.map((usuarioActual) => (
        usuarioActual.idUsuario === usuario.idUsuario
          ? { ...usuarioActual, estado: respuesta.usuario?.estado ?? nuevoEstado }
          : usuarioActual
      )));
      setEstadoPendiente(null);

      await Swal.fire({
        text: respuesta.mensaje,
        icon: "success",
        confirmButtonText: "Aceptar"
      });

      if (Number(usuarioSesion.idUsuario) === usuario.idUsuario && nuevoEstado !== 1) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }

      setRevision((actual) => actual + 1);
    } catch (error) {
      setEstadoPendiente(null);

      if (error.response?.status === 401) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }

      await Swal.fire({
        text: error.response?.data?.mensaje ?? "No se pudo actualizar el estado del usuario.",
        icon: "error",
        confirmButtonText: "Aceptar"
      });

      if (error.response?.status === 404) setRevision((actual) => actual + 1);
    } finally {
      setEstadoPendiente(null);
      operacionEnCurso.current = false;
      setOperando(false);
    }
  };

  const columns = [
    { key: "nombreUsuario", header: "Usuario", width: "17%" },
    { key: "nombreCompleto", header: "Nombre completo", width: "23%" },
    { key: "correo", header: "Correo", width: "24%" },
    {
      key: "estado",
      header: "Estado",
      width: "18%",
      render: (usuario) => (
        <select
          className="form-select form-select-sm usuario-selector-estado"
          aria-label={`Estado de ${usuario.nombreUsuario}`}
          value={estadoPendiente?.idUsuario === usuario.idUsuario
            ? estadoPendiente.estado
            : usuario.estado}
          disabled={operando || cargando}
          onChange={(event) => cambiarEstado(usuario, Number(event.target.value))}
        >
          {estadosUsuario.map((estado) => (
            <option key={estado.valor} value={estado.valor}>
              {estado.nombre}
            </option>
          ))}
        </select>
      )
    },
    {
      key: "acciones",
      header: "Acciones",
      width: "18%",
      render: (usuario) => (
        <div className="crud-row-actions">
          <ActionButton
            icon="bi-pencil-square"
            round
            title={`Editar a ${usuario.nombreUsuario}`}
            disabled={operando || cargando}
            onClick={() => navigate(`/usuarios/editar/${usuario.idUsuario}`)}
          />
          <ActionButton
            icon="bi-trash"
            round
            title={`Eliminar a ${usuario.nombreUsuario}`}
            disabled={operando || cargando}
            onClick={() => eliminarUsuario(usuario)}
          />

        </div>
      )
    }
  ];

  return (
    <div className="crud-page usuarios-page">
      <ModuleHeader title="Administración de Usuarios">
        <ActionButton
          icon="bi-file-earmark-plus"
          disabled={operando}
          onClick={() => navigate("/usuarios/nuevo")}
        >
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
          rows={usuarios}
          keyField="idUsuario"
          loading={cargando}
          emptyMessage={errorListado ? "" : "No hay usuarios registrados."}
        />

        <TablePagination
          pageNumber={pageNumber}
          pageSize={CANTIDAD_POR_PAGINA}
          totalCount={totalCount}
          totalPages={totalPages}
          showRecordCount={false}
          showPageSizeSelector={false}
          disabled={cargando || operando || errorListado}
          onPageChange={setPageNumber}
        />
      </ModulePanel>
    </div>
  );
}

export default Usuarios;
