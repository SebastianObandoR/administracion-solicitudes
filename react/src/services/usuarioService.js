import axios from "axios";
import { getAccessToken } from "./authService";

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL
});

api.interceptors.request.use((configuracion) => {
  const token = getAccessToken();

  if (token) {
    configuracion.headers.Authorization = `Bearer ${token}`;
  }

  return configuracion;
});

export const getUsuarios = async (pageNumber = 1, pageSize = 10, signal) => {
  const respuesta = await api.get("/api/usuarios/page", {
    params: { pageNumber, pageSize },
    signal
  });

  return respuesta.data;
};

export const getUsuarioById = async (idUsuario, signal) => {
  const respuesta = await api.get(`/api/usuarios/${idUsuario}`, { signal });
  return respuesta.data;
};

export const createUsuario = async (datosUsuario) => {
  const respuesta = await api.post("/api/usuarios", datosUsuario);
  return respuesta.data;
};

export const updateUsuario = async (idUsuario, datosUsuario) => {
  const respuesta = await api.put(`/api/usuarios/${idUsuario}`, datosUsuario);
  return respuesta.data;
};

export const updateEstadoUsuario = async (idUsuario, estado) => {
  const respuesta = await api.patch(`/api/usuarios/${idUsuario}/estado`, { estado });
  return respuesta.data;
};

export const deleteUsuario = async (idUsuario) => {
  const respuesta = await api.delete(`/api/usuarios/${idUsuario}`);
  return respuesta.data;
};
