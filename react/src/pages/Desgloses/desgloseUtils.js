import Swal from "sweetalert2";

export const MESES = [
  "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
  "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
];

export const TASA_IVA = 0.13;
export const HORAS_MAXIMAS = 999.99;
export const MONTO_MAXIMO = 88495575.21;
export const OBSERVACIONES_MAXIMAS = 500;

export function nombreMes(mes) {
  return MESES[Number(mes) - 1] ?? String(mes ?? "-");
}

export function formatearMonto(valor) {
  return Number(valor ?? 0).toLocaleString("es-CR", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  });
}

export function calcularIva(monto) {
  const valor = Number(monto);
  if (!Number.isFinite(valor) || valor < 0) return 0;
  return Math.round(valor * TASA_IVA * 100) / 100;
}

export function mostrarValidaciones(mensajes) {
  const contenido = document.createElement("div");
  contenido.className = "solicitud-validaciones";
  const descripcion = document.createElement("p");
  descripcion.textContent = "Corrija los siguientes errores:";
  contenido.appendChild(descripcion);
  const lista = document.createElement("ul");
  mensajes.forEach((mensaje) => {
    const elemento = document.createElement("li");
    elemento.textContent = mensaje;
    lista.appendChild(elemento);
  });
  contenido.appendChild(lista);
  return Swal.fire({
    title: "Revise los datos ingresados",
    html: contenido,
    icon: "warning",
    confirmButtonText: "Aceptar",
    confirmButtonColor: "#2d7a78"
  });
}
