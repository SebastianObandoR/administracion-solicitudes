import axios from "axios";
import { getAccessToken } from "./authService";

const api = axios.create({ baseURL: import.meta.env.VITE_API_URL });
api.interceptors.request.use((configuracion) => {
  const token = getAccessToken();
  if (token) configuracion.headers.Authorization = `Bearer ${token}`;
  return configuracion;
});

export const getUsuariosReporteTareas = async (signal) =>
  (await api.get("/api/reportes/tareas-usuario/usuarios", { signal })).data;

export const getReporteTareasUsuario = async (idUsuario, mes, anio, signal) =>
  (await api.get("/api/reportes/tareas-usuario", { params: { idUsuario, mes, anio }, signal })).data;