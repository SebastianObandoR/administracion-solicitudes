import axios from "axios";
import { getAccessToken } from "./authService";

const api = axios.create({ baseURL: import.meta.env.VITE_API_URL });
api.interceptors.request.use((configuracion) => {
  const token = getAccessToken();
  if (token) configuracion.headers.Authorization = `Bearer ${token}`;
  return configuracion;
});

export const getTareas = async (idSolicitud, pageNumber = 1, signal) => {
  const respuesta = await api.get(`/api/solicitudes/${idSolicitud}/tareas/page`, {
    params: { pageNumber, pageSize: 10 }, signal
  });
  return respuesta.data;
};

export const getOpcionesTarea = async (idSolicitud, signal) =>
  (await api.get(`/api/solicitudes/${idSolicitud}/tareas/opciones`, { signal })).data;

export const getTarea = async (idSolicitud, idTarea, signal) =>
  (await api.get(`/api/solicitudes/${idSolicitud}/tareas/${idTarea}`, { signal })).data;

export const createTarea = async (idSolicitud, datos) =>
  (await api.post(`/api/solicitudes/${idSolicitud}/tareas`, datos)).data;

export const updateTarea = async (idSolicitud, idTarea, datos) =>
  (await api.put(`/api/solicitudes/${idSolicitud}/tareas/${idTarea}`, datos)).data;

export const deleteTarea = async (idSolicitud, idTarea) =>
  (await api.delete(`/api/solicitudes/${idSolicitud}/tareas/${idTarea}`)).data;