import axios from "axios";
import { getAccessToken } from "./authService";

const api = axios.create({ baseURL: import.meta.env.VITE_API_URL });
api.interceptors.request.use((configuracion) => {
  const token = getAccessToken();
  if (token) configuracion.headers.Authorization = `Bearer ${token}`;
  return configuracion;
});

export const getDesgloses = async (idSolicitud, pageNumber = 1, signal) => {
  const respuesta = await api.get(`/api/solicitudes/${idSolicitud}/desgloses/page`, {
    params: { pageNumber, pageSize: 10 }, signal
  });
  return respuesta.data;
};

export const getDesglose = async (idSolicitud, mes, anio, signal) =>
  (await api.get(`/api/solicitudes/${idSolicitud}/desgloses/${mes}/${anio}`, { signal })).data;

export const createDesglose = async (idSolicitud, datos) =>
  (await api.post(`/api/solicitudes/${idSolicitud}/desgloses`, datos)).data;

export const updateDesglose = async (idSolicitud, mesOriginal, anioOriginal, datos) =>
  (await api.put(`/api/solicitudes/${idSolicitud}/desgloses/${mesOriginal}/${anioOriginal}`, datos)).data;

export const deleteDesglose = async (idSolicitud, mes, anio) =>
  (await api.delete(`/api/solicitudes/${idSolicitud}/desgloses/${mes}/${anio}`)).data;
