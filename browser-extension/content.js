// Monitor de Uso de Aplicaciones - lector de contacto activo de WhatsApp Web
//
// Este script corre SOLO dentro de web.whatsapp.com (ver manifest.json).
// Su unico trabajo es leer el nombre del contacto o grupo que ya se ve en
// pantalla, en el encabezado de la conversacion abierta, y mandarselo al
// background script de esta misma extension (ver background.js), que es
// quien realmente se comunica con el Monitor de Uso de Aplicaciones.
//
// NO lee, ni guarda, ni envia el contenido de ningun mensaje, ni la lista
// de contactos, ni nada mas alla de ese nombre visible en el encabezado.
//
// Limitacion conocida: WhatsApp Web puede cambiar su estructura interna en
// cualquier actualizacion, lo que puede hacer que los selectores de abajo
// dejen de encontrar el encabezado. Si eso pasa, el monitor simplemente
// deja de recibir el nombre del contacto (sigue registrando el tiempo de
// uso de WhatsApp Web normalmente, solo sin el detalle del contacto).

const INTERVALO_MS = 3000;

const SELECTORES_ENCABEZADO = [
  "#main header span[title]",
  "#main header ._ao3e",
  "#main header span[dir='auto']",
];

function obtenerContactoActivo() {
  for (const selector of SELECTORES_ENCABEZADO) {
    const elemento = document.querySelector(selector);
    const texto = (elemento && (elemento.getAttribute("title") || elemento.textContent)) || "";
    const limpio = texto.trim();
    if (limpio.length > 0) {
      return limpio;
    }
  }
  return null;
}

setInterval(() => {
  const contacto = obtenerContactoActivo();
  if (contacto) {
    // El background script es quien realmente llama a localhost: una
    // pagina web normal (este content script) no tiene permiso para
    // hacerlo por la politica de seguridad "Private Network Access" de
    // Chrome, pero el background script de una extension si.
    chrome.runtime.sendMessage({ contacto });
  }
}, INTERVALO_MS);
