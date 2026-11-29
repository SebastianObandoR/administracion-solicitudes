import { useEffect, useRef, useState } from "react";
import { useNavigate, useOutletContext, useParams } from "react-router-dom";
import Swal from "sweetalert2";
import ActionButton from "../../components/ui/ActionButton";
import ModuleHeader from "../../components/ui/ModuleHeader";
import ModulePanel from "../../components/ui/ModulePanel";
import { getUsuarioById, createUsuario, updateUsuario } from "../../services/usuarioService";
import { logout } from "../../services/authService";

const datosIniciales = {
  nombreUsuario: "",
  nombreCompleto: "",
  correo: "",
  contrasena: "",
  estado: "1"
};

function UsuarioFormulario() {
  const navigate = useNavigate();
  const { id } = useParams();
  const { usuario: usuarioSesion } = useOutletContext();
  const editar = Boolean(id);
  const [datosUsuario, setDatosUsuario] = useState(datosIniciales);
  const [cargando, setCargando] = useState(editar);
  const [guardando, setGuardando] = useState(false);
  const guardadoEnCurso = useRef(false);

  useEffect(() => {
    if (!editar) return;
    const controlador = new AbortController();

    const cargarUsuario = async () => {
      try {
        const usuario = await getUsuarioById(id, controlador.signal);
        if (controlador.signal.aborted) return;

        setDatosUsuario({
          nombreUsuario: usuario.nombreUsuario,
          nombreCompleto: usuario.nombreCompleto,
          correo: usuario.correo,
          contrasena: "",
          estado: String(usuario.estado)
        });
      } catch (error) {
        if (controlador.signal.aborted) return;

        if (error.response?.status === 401) {
          logout();
          navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
          return;
        }

        await Swal.fire({
          icon: "error",
          title: "Error",
          text: error.response?.data?.mensaje ?? "No se pudo cargar el usuario.",
          confirmButtonText: "Aceptar",
          confirmButtonColor: "#287d7b"
        });

        if (!controlador.signal.aborted) navigate("/usuarios", { replace: true });
      } finally {
        if (!controlador.signal.aborted) setCargando(false);
      }
    };

    cargarUsuario();
    return () => controlador.abort();
  }, [id, editar, navigate]);

  const cambiarDato = (event) => {
    const { name, value } = event.target;
    setDatosUsuario((actual) => ({ ...actual, [name]: value }));
  };

  const guardarUsuario = async (event) => {
    event.preventDefault();
    if (guardadoEnCurso.current || cargando) return;
    guardadoEnCurso.current = true;
    setGuardando(true);

    const entrada = {
      nombreUsuario: datosUsuario.nombreUsuario.trim(),
      nombreCompleto: datosUsuario.nombreCompleto.trim(),
      correo: datosUsuario.correo.trim(),
      contrasena: datosUsuario.contrasena,
      estado: Number(datosUsuario.estado)
    };

    try {
      let mensajeValidacion = "";

      if (!entrada.nombreUsuario || !entrada.nombreCompleto || !entrada.correo
        || !entrada.contrasena.trim() || !datosUsuario.estado) {
        mensajeValidacion = "Todos los datos son requeridos.";
      } else if (entrada.nombreUsuario.length > 100) {
        mensajeValidacion = "El nombre de usuario no puede superar los 100 caracteres.";
      } else if (entrada.nombreCompleto.length > 200) {
        mensajeValidacion = "El nombre completo no puede superar los 200 caracteres.";
      } else if (entrada.correo.length > 200) {
        mensajeValidacion = "El correo no puede superar los 200 caracteres.";
      } else if (!/^[^\s@]+@[^\s@]+$/.test(entrada.correo)) {
        mensajeValidacion = "Ingrese un correo electrónico válido.";
      } else if (![1, 2, 3].includes(entrada.estado)) {
        mensajeValidacion = "Estado de usuario inválido.";
      }

      if (mensajeValidacion) {
        await Swal.fire({
          icon: "warning",
          title: "Validación",
          text: mensajeValidacion,
          confirmButtonText: "Aceptar",
          confirmButtonColor: "#287d7b"
        });
        return;
      }

      const respuesta = editar
        ? await updateUsuario(id, entrada)
        : await createUsuario(entrada);

      setDatosUsuario((actual) => ({ ...actual, contrasena: "" }));

      if (editar && Number(usuarioSesion.idUsuario) === Number(id) && entrada.estado !== 1) {
        await Swal.fire({
          icon: "success",
          title: "Operación realizada",
          text: respuesta.mensaje,
          confirmButtonText: "Aceptar",
          confirmButtonColor: "#287d7b"
        });
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }

      navigate("/usuarios", { replace: true, state: { mensajeExito: respuesta.mensaje } });
    } catch (error) {
      if (error.response?.status === 401) {
        logout();
        navigate("/login", { replace: true, state: { motivo: "sinSesion" } });
        return;
      }

      await Swal.fire({
        icon: error.response?.status === 400 ? "warning" : "error",
        title: error.response?.status === 400 ? "Validación" : "Error",
        text: error.response?.data?.mensaje ?? "No se pudo guardar el usuario.",
        confirmButtonText: "Aceptar",
        confirmButtonColor: "#287d7b"
      });

      if (error.response?.status === 404) navigate("/usuarios", { replace: true });
    } finally {
      guardadoEnCurso.current = false;
      setGuardando(false);
    }
  };

  if (cargando) {
    return (
      <div className="crud-page crud-loading">
        <div className="spinner-border text-success" role="status"><span className="visually-hidden">Cargando</span></div>
        <span>Cargando usuario...</span>
      </div>
    );
  }

  return (
    <form className="crud-page" onSubmit={guardarUsuario} noValidate>
      <ModuleHeader title={editar ? "Editar usuario" : "Nuevo usuario"}>
        <ActionButton icon="bi-arrow-left" round title="Volver al listado" disabled={guardando} onClick={() => navigate("/usuarios")} />
        <ActionButton icon="bi-floppy" round title="Guardar" type="submit" disabled={guardando} />
      </ModuleHeader>

      <ModulePanel title="Formulario Usuario">
        <div className="mb-3">
          <label htmlFor="nombreUsuario" className="form-label crud-label">Nombre de usuario</label>
          <input
            id="nombreUsuario"
            name="nombreUsuario"
            type="text"
            className="form-control crud-input"
            value={datosUsuario.nombreUsuario}
            onChange={cambiarDato}
            maxLength={100}
            autoComplete="off"
            required
            disabled={guardando}
          />
        </div>

        <div className="mb-3">
          <label htmlFor="nombreCompleto" className="form-label crud-label">Nombre completo</label>
          <input
            id="nombreCompleto"
            name="nombreCompleto"
            type="text"
            className="form-control crud-input"
            value={datosUsuario.nombreCompleto}
            onChange={cambiarDato}
            maxLength={200}
            autoComplete="off"
            required
            disabled={guardando}
          />
        </div>

        <div className="mb-3">
          <label htmlFor="correoUsuario" className="form-label crud-label">Correo</label>
          <input
            id="correoUsuario"
            name="correo"
            type="email"
            className="form-control crud-input"
            value={datosUsuario.correo}
            onChange={cambiarDato}
            maxLength={200}
            autoComplete="off"
            required
            disabled={guardando}
          />
        </div>

        <div className="mb-3">
          <label htmlFor="contrasenaUsuario" className="form-label crud-label">Contraseña</label>
          <input
            id="contrasenaUsuario"
            name="contrasena"
            type="password"
            className="form-control crud-input"
            value={datosUsuario.contrasena}
            onChange={cambiarDato}
            autoComplete="new-password"
            required
            disabled={guardando}
          />
        </div>

        <div className="mb-3">
          <label htmlFor="estadoUsuario" className="form-label crud-label">Estado</label>
          <select id="estadoUsuario" name="estado" className="form-select crud-input" value={datosUsuario.estado}
            onChange={cambiarDato} required disabled={guardando}>
            <option value="1">Activo</option>
            <option value="2">Inactivo</option>
            <option value="3">Bloqueado</option>
          </select>
        </div>
      </ModulePanel>
    </form>
  );
}

export default UsuarioFormulario;
