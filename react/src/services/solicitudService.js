import axios from "axios";
import { getAccessToken } from "./authService";

const api = axios.create({ baseURL: import.meta.env.VITE_API_URL });

api.interceptors.request.use((configuracion) => {
  const token = getAccessToken();
  if (token) configuracion.headers.Authorization = `Bearer ${token}`;
  return configuracion;
});

export const getSolicitudes = async (pageNumber = 1, signal) => {
  const respuesta = await api.get("/api/solicitudes/page", {
    params: { pageNumber, pageSize: 5 },
    signal
  });
  return respuesta.data;
};

export const getSolicitudById = async (idSolicitud, signal) => {
  const respuesta = await api.get(`/api/solicitudes/${idSolicitud}`, { signal });
  return respuesta.data;
};

export const getOpcionesSolicitud = async (signal) => {
  const respuesta = await api.get("/api/solicitudes/opciones", { signal });
  return respuesta.data;
};

export const createSolicitud = async (datosSolicitud) => {
  const respuesta = await api.post("/api/solicitudes", datosSolicitud);
  return respuesta.data;
};

export const updateSolicitud = async (idSolicitud, datosSolicitud) => {
  const respuesta = await api.put(`/api/solicitudes/${idSolicitud}`, datosSolicitud);
  return respuesta.data;
};

export const deleteSolicitud = async (idSolicitud) => {
  const respuesta = await api.delete(`/api/solicitudes/${idSolicitud}`);
  return respuesta.data;
};
