import axios from "axios";
import { getAccessToken } from "./authService";

const api = axios.create({ baseURL: import.meta.env.VITE_API_URL });
api.interceptors.request.use((configuracion) => {
  const token = getAccessToken();
  if (token) configuracion.headers.Authorization = `Bearer ${token}`;
  return configuracion;
});

export const getReporteFacturacion = async (mes, anio, signal) =>
  (await api.get("/api/reportes/facturacion-mensual", { params: { mes, anio }, signal })).data;
