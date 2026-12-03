import axios from "axios";
import { getAccessToken } from "./authService";

const api = axios.create({ baseURL: import.meta.env.VITE_API_URL });
api.interceptors.request.use((configuracion) => {
  const token = getAccessToken();
  if (token) configuracion.headers.Authorization = `Bearer ${token}`;
  return configuracion;
});

export const getSolicitudesReporte = async (signal) =>
  (await api.get("/api/reportes/tareas-por-solicitud/solicitudes", { signal })).data;

export const getReporteTareasSolicitud = async (idSolicitud, mes, anio, signal) =>
  (await api.get("/api/reportes/tareas-por-solicitud", { params: { idSolicitud, mes, anio }, signal })).data;