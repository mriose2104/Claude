# Extension - Contacto activo de WhatsApp Web

Esta extension es **opcional**. Sin ella, el Monitor de Uso de Aplicaciones
sigue registrando el tiempo de uso de WhatsApp Web normalmente, solo que
sin saber el nombre del contacto/chat especifico (porque WhatsApp Web
nunca cambia su direccion web segun el chat abierto, asi que esa
informacion no esta disponible por ningun otro medio).

**Que hace:** lee el nombre del contacto o grupo que ya se ve en pantalla
en el encabezado del chat abierto, y se lo manda al monitor instalado en
este mismo equipo (nunca sale a internet). No lee, ni guarda, ni envia el
contenido de ningun mensaje.

## Instalar en Chrome o Edge

1. Copia la carpeta `browser-extension` completa al equipo donde esta
   instalado el monitor (si ya clonaste/copiaste el proyecto completo, ya
   la tienes).
2. Abre Chrome (o Edge) y ve a `chrome://extensions` (o `edge://extensions`).
3. Activa **"Modo de desarrollador"** (interruptor arriba a la derecha).
4. Clic en **"Cargar descomprimida"** (o "Load unpacked").
5. Selecciona la carpeta `browser-extension`.
6. Deberia aparecer "Monitor de Uso de Aplicaciones - Contacto WhatsApp Web"
   en la lista de extensiones, activada.

Windows puede mostrar un aviso de "extension no verificada" la primera vez
que Chrome arranca con ella instalada — es normal para extensiones
cargadas sin pasar por la Chrome Web Store; solo hay que confirmar que se
confia en ella (la misma instalada aqui).

## Verificar que funciona

1. Con el monitor corriendo (`AppUsageMonitor.MonitorService.exe` activo),
   abre `web.whatsapp.com`, abre cualquier chat y dejalo con el foco unos
   segundos.
2. Revisa el Dashboard, pestana "Historial y reportes", filtrando por
   "WhatsApp Web" — la columna "Link" deberia mostrar el nombre del
   contacto/grupo en vez de la direccion web.

Si sigue mostrando "(sin contacto detectado; revisa que la extension este
instalada)", confirma que la extension sigue activada en
`chrome://extensions` y que no se desactivo sola.

## Si deja de funcionar tras una actualizacion de WhatsApp Web

WhatsApp Web puede cambiar su estructura interna en cualquier momento, lo
que podria hacer que `content.js` deje de encontrar el nombre del
contacto. En ese caso el tiempo de uso de WhatsApp Web se sigue
registrando igual, solo sin el nombre del contacto. Avisa para actualizar
los selectores de `content.js` si esto pasa.
