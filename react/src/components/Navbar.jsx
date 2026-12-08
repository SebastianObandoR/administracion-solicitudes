import { useLocation } from "react-router-dom";

import { useMatch } from "react-router-dom";

function Navbar({ usuario, onLogout, onToggleMenu }) {
  const location = useLocation();

  let titulo = "Inicio";

  if (location.pathname === "/solicitudes") {
    titulo = "Solicitudes";
  } else if (/^\/solicitudes\/\d+\/desgloses$/.test(location.pathname)) {
    titulo = "Desgloses de solicitud";
  } else if (/^\/solicitudes\/\d+\/desgloses\/nuevo$/.test(location.pathname)) {
    titulo = "Nuevo desglose";
  } else if (/^\/solicitudes\/\d+\/desgloses\/editar\//.test(location.pathname)) {
    titulo = "Editar desglose";
  } else if (/^\/solicitudes\/\d+\/tareas$/.test(location.pathname)) {
    titulo = "Tareas de solicitud";
  } else if (/^\/solicitudes\/\d+\/tareas\/nuevo$/.test(location.pathname)) {
    titulo = "Nueva tarea";
  } else if (/^\/solicitudes\/\d+\/tareas\/editar\//.test(location.pathname)) {
    titulo = "Editar tarea";
  } else if (location.pathname === "/reportes/facturacion") {
    titulo = "Facturacion mensual";
  } else if (location.pathname === "/solicitudes/nuevo") {
    titulo = "Nueva solicitud";
  } else if (location.pathname.startsWith("/solicitudes/editar/")) {
    titulo = "Editar solicitud";
  } else if (location.pathname === "/usuarios") {
    titulo = "Usuarios";
  } else if (location.pathname === "/usuarios/nuevo") {
    titulo = "Nuevo usuario";
  } else if (location.pathname.startsWith("/usuarios/editar/")) {
    titulo = "Editar usuario";
  } else if (location.pathname === "/estados") {
    titulo = "Estados de solicitudes";
  } else if (location.pathname === "/estados/nuevo") {
    titulo = "Nuevo estado";
  } else if (location.pathname.startsWith("/estados/editar/")) {
    titulo = "Editar estado";
  } else if (location.pathname === "/representantes") {
    titulo = "Representantes";
  } else if (location.pathname === "/representantes/nuevo") {
    titulo = "Nuevo representante";
  } else if (location.pathname.startsWith("/representantes/editar/")) {
    titulo = "Editar representante";
  }

  return (
    <header className="app-navbar">
      <div className="navbar-location">
        <button
          type="button"
          className="navbar-menu-button"
          onClick={onToggleMenu}
          aria-label="Abrir menu"
        >
          <i className="bi bi-list"></i>
        </button>

        <div>
          <span className="navbar-label">
            AREA DE TRABAJO
          </span>
          <h3>{titulo}</h3>
        </div>
      </div>

      <div className="navbar-user">
        <div className="navbar-user-info">
          <span>Sesion actual</span>
          <strong>{usuario?.nombreCompleto}</strong>
        </div>

        <div className="navbar-avatar">
          <i className="bi bi-person"></i>
        </div>

        <button
          type="button"
          className="navbar-logout"
          onClick={onLogout}
          title="Cerrar sesion"
          aria-label="Cerrar sesion"
        >
          <i className="bi bi-box-arrow-right"></i>
        </button>
      </div>
    </header>
  );
}

export default Navbar;