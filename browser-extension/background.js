// Monitor de Uso de Aplicaciones - mensajero hacia el monitor local
//
// Recibe el nombre del contacto activo desde content.js (que lo lee de la
// pantalla de WhatsApp Web) y se lo envia al Monitor de Uso de
// Aplicaciones que corre en este mismo equipo (http://localhost, nunca
// sale a internet). Corre como background script de la extension, no
// como parte de la pagina web, por lo que no esta sujeto a la politica
// "Private Network Access" que bloquea a las paginas normales llamar a
// localhost.

const ENDPOINT = "http://localhost:58431/whatsapp-contacto";

chrome.runtime.onMessage.addListener((mensaje) => {
  if (!mensaje || !mensaje.contacto) return;

  fetch(ENDPOINT, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ contacto: mensaje.contacto }),
  }).catch(() => {
    // El monitor puede no estar corriendo en este momento; no es un error
    // que la extension deba mostrar ni reintentar de forma especial.
  });
});
