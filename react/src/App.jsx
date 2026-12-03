import {
  BrowserRouter,
  Routes,
  Route,
  Navigate
} from "react-router-dom";

import Login from "./pages/login/Login";
import Bienvenida from "./pages/Bienvenida/Bienvenida";
import Estados from "./pages/Estados/Estados";
import EstadoFormulario from "./pages/Estados/EstadoFormulario";
import Representantes from "./pages/Representantes/Representantes";
import RepresentanteFormulario from "./pages/Representantes/RepresentanteFormulario";
import Usuarios from "./pages/Usuarios/Usuarios";
import UsuarioFormulario from "./pages/Usuarios/UsuarioFormulario";
import Solicitudes from "./pages/Solicitudes/Solicitudes";
import SolicitudFormulario from "./pages/Solicitudes/SolicitudFormulario";
import Desgloses from "./pages/Desgloses/Desgloses";
import DesgloseFormulario from "./pages/Desgloses/DesgloseFormulario";
import Tareas from "./pages/Tareas/Tareas";
import TareaFormulario from "./pages/Tareas/TareaFormulario";
import FacturacionMensual from "./pages/Reportes/FacturacionMensual";
import TareasPorUsuario from "./pages/Reportes/TareasPorUsuario";
import TareasPorSolicitud from "./pages/Reportes/TareasPorSolicitud";
import ProtectedRoute from "./routes/ProtectedRoute";
import AppLayout from "./components/AppLayout";
import { getAccessToken } from "./services/authService";

import "./styles/crud.css";

function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route
          path="/"
          element={
            <Navigate
              to={getAccessToken() ? "/bienvenida" : "/login"}
              replace
            />
          }
        />

        <Route path="/login" element={<Login />} />

        <Route element={<ProtectedRoute />}>
          <Route element={<AppLayout />}>
            <Route
              path="/bienvenida"
              element={<Bienvenida />}
            />

            <Route
              path="/estados"
              element={<Estados />}
            />

            <Route
              path="/estados/nuevo"
              element={<EstadoFormulario />}
            />

            <Route
              path="/estados/editar/:id"
              element={<EstadoFormulario />}
            />

            <Route
              path="/representantes"
              element={<Representantes />}
            />

            <Route
              path="/representantes/nuevo"
              element={<RepresentanteFormulario />}
            />

            <Route
              path="/representantes/editar/:id"
              element={<RepresentanteFormulario />}
            />
            <Route path="/usuarios" element={<Usuarios />} />
            <Route path="/usuarios/nuevo" element={<UsuarioFormulario />} />
            <Route path="/usuarios/editar/:id" element={<UsuarioFormulario />} />
            <Route path="/solicitudes" element={<Solicitudes />} />
            <Route path="/solicitudes/nuevo" element={<SolicitudFormulario />} />
            <Route path="/solicitudes/editar/:id" element={<SolicitudFormulario />} />
            <Route path="/solicitudes/:id/desgloses" element={<Desgloses />} />
            <Route path="/solicitudes/:id/desgloses/nuevo" element={<DesgloseFormulario />} />
            <Route path="/solicitudes/:id/desgloses/editar/:mes/:anio" element={<DesgloseFormulario />} />
            <Route path="/solicitudes/:id/tareas" element={<Tareas />} />
            <Route path="/solicitudes/:id/tareas/nuevo" element={<TareaFormulario />} />
            <Route path="/solicitudes/:id/tareas/editar/:idTarea" element={<TareaFormulario />} />
            <Route path="/reportes/facturacion" element={<FacturacionMensual />} />
            <Route path="/reportes/tareas-usuario" element={<TareasPorUsuario />} />
            <Route path="/reportes/tareas-solicitud" element={<TareasPorSolicitud />} />
          </Route>
        </Route>

        <Route
          path="*"
          element={<Navigate to="/" replace />}
        />
      </Routes>
    </BrowserRouter>
  );
}

export default App;