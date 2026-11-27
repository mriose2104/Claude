# Monitor de Uso de Aplicaciones

Aplicacion para Windows 10/11 que registra localmente que programas se
ejecutan en el equipo, quien los usa, cuando se abrieron/cerraron y cuanto
tiempo estuvieron activos. Incluye un motor de deteccion que corre en
segundo plano (sin ventana visible) y un panel (dashboard) con reportes y
exportacion.

## Que registra y que NO registra

**Si registra:** usuario de Windows, nombre del proceso y de la aplicacion,
fecha/hora de inicio y fin, duracion, y si esta abierta o cerrada.

**No registra:** contrasenas, pulsaciones de teclado (no es un keylogger),
contenido de ventanas ni capturas de pantalla. Toda la informacion se guarda
en una base de datos **local** (SQLite); nada se envia a internet. Esto se
muestra tambien dentro del dashboard, en la pestana "Que se monitorea".

## Arquitectura / estructura del proyecto

```
AppUsageMonitor.sln
src/
  AppUsageMonitor.Database/       Esquema SQLite (tabla UsoAplicaciones) y repositorio de datos
  AppUsageMonitor.MonitorService/ Motor de deteccion: detecta apertura/cierre de programas
  AppUsageMonitor.Reports/        Consultas agregadas (totales, ranking) y exportacion CSV/Excel
  AppUsageMonitor.Dashboard/      Interfaz WPF: panel principal, historial, reportes, icono en bandeja
installer/
  publish-all.ps1                   Publica los binarios listos para instalar
  install-monitor-task.ps1          Registra la tarea programada del motor de deteccion (auto-inicio)
  uninstall-monitor-task.ps1        Detiene y elimina esa tarea
  uninstall-service.ps1             Limpieza de una instalacion antigua (servicio de Windows, retirado)
  install-dashboard-autostart.ps1   Hace que el dashboard abra minimizado con Windows
  uninstall-dashboard-autostart.ps1
```

### Por que "tarea programada" y no "servicio de Windows" clasico

La version original de este proyecto instalaba el motor de deteccion como
servicio de Windows (`LocalSystem`), como suele pedirse en este tipo de
herramientas. **En pruebas reales se confirmo que no funciona**: un
servicio `LocalSystem` corre en la Sesion 0 de Windows, aislada de las
sesiones interactivas de los usuarios desde Windows Vista (proteccion
contra ataques de "shatter"). Un proceso en la Sesion 0 no tiene acceso a
las ventanas de los programas que un usuario abre en su escritorio, asi
que el servicio quedaba "Running" pero detectaba cero actividad siempre.

La solucion, igual a la que usan herramientas reales de seguimiento de
tiempo, es registrar el motor de deteccion como **tarea programada que
corre dentro de la sesion de cada usuario**: arranca sola al iniciar
sesion (sin que el usuario abra nada) y sin mostrar ninguna ventana
(`AppUsageMonitor.MonitorService.exe` se compila con
`OutputType=WinExe`), pero conserva acceso normal a las ventanas de esa
sesion. Ver `installer/install-monitor-task.ps1`.

### Como se evitan duplicados (minimizar, cambiar de ventana, cerrar, reiniciar)

`ProcessMonitor` (en `AppUsageMonitor.MonitorService`) sondea la lista de
procesos cada pocos segundos y solo considera procesos con una ventana
principal visible (aplicaciones de escritorio reales, no procesos de
sistema en segundo plano). Se guarda **una sola fila por sesion**:

- Se crea una fila nueva unicamente cuando aparece un PID que no se conocia
  (apertura real del programa).
- Minimizar, cambiar de foco entre ventanas o solapar aplicaciones **no**
  modifica la lista de procesos en ejecucion, asi que no genera filas
  nuevas ni duplicados.
- La fila se cierra (Estado = "Cerrado") cuando el PID desaparece de la
  lista, es decir, cuando el proceso realmente termina.
- Si Windows se reinicia o el monitor se detiene de forma abrupta, al
  volver a iniciar se cierran automaticamente las sesiones que hayan
  quedado "Abierto" de la ejecucion anterior (`CloseDanglingSessions`),
  para que no queden colgadas indefinidamente.

### Que mide `DuracionSegundos`: tiempo activo, no tiempo abierto

`HoraInicio`/`HoraFin` siguen el ciclo de vida del proceso (cuando se abre
y cuando se cierra). `DuracionSegundos`, en cambio, mide **tiempo activo**:
en cada sondeo se compara la ventana en primer plano
(`NativeMethods.GetForegroundProcessId`) contra las sesiones abiertas, y
solo la que tiene el foco en ese instante suma el intervalo de sondeo a su
acumulado (que se va guardando en la base de datos mientras la sesion
sigue abierta, no solo al cerrarla). Una aplicacion abierta de fondo sin
usarse no suma tiempo; solo cuenta mientras realmente esta en uso.

### Sitios web (navegacion en Chrome/Edge)

Mientras Chrome o Edge estan en primer plano, el monitor copia y consulta
brevemente el archivo `History` local del navegador (el mismo que ya
guarda en el disco) para leer el dominio y el link exacto de la pagina
visitada mas recientemente, y registra una fila separada con ese tiempo
(columna `Url`), ademas de la fila normal de "Google Chrome". Nunca se lee
el contenido de la pagina (texto, imagenes, mensajes), solo su direccion.

Dos modos, controlados en `appsettings.json` del monitor:
- `Monitoring:RastrearTodosLosSitios` (`true` por defecto en este
  proyecto): registra **cualquier** dominio visitado, usando el dominio
  tal cual como nombre (ej. "netflix.com") si no tiene un nombre mas
  lindo configurado. Es la opcion mas detallada, y la mas invasiva de la
  privacidad de navegacion.
- `Monitoring:SitiosWeb` (dominio -> nombre a mostrar): le da nombres
  bonitos a dominios conocidos (ej. "youtube.com" -> "YouTube"). Si
  `RastrearTodosLosSitios` es `false`, esta lista pasa a ser ademas el
  filtro: solo se registran por separado los dominios que esten aqui, el
  resto queda contando solo como "Google Chrome"/"Microsoft Edge" en
  general, sin su propio link.

Limitaciones a tener en cuenta:
- Solo Chrome y Edge (perfil "Default"); no Firefox.
- El historial solo se actualiza al navegar a una pagina nueva, no al
  cambiar entre pestañas ya cargadas sin recargar, asi que con varias
  pestañas abiertas puede quedar desactualizado respecto a cual se ve en
  pantalla en ese momento.
- El link exacto solo es util en sitios que cambian de URL por pantalla
  (YouTube: `.../watch?v=...`). Apps de una sola pagina como Gmail o
  WhatsApp Web casi no cambian su URL al abrir un correo/chat distinto,
  asi que ahi el link va a quedar casi siempre en su direccion base.

### Contacto activo de WhatsApp Web (control parental)

Caso especifico: para supervision parental de un menor de edad, puede ser
necesario saber con que contacto/grupo esta hablando, no solo cuanto
tiempo paso en WhatsApp Web. Como ese dato no esta en la URL ni en el
historial (ver limitacion arriba), se resuelve con una extension de
navegador separada (carpeta `browser-extension/`, instrucciones en su
propio README) que lee el nombre del contacto directamente del encabezado
del chat abierto (lo que ya se ve en pantalla) y se lo manda a un pequeno
servidor HTTP local del monitor (`WhatsAppContactListener`, solo acepta
conexiones del mismo equipo, puerto 58431). Nunca lee el contenido de los
mensajes ni la lista de contactos.

Esta es una funcion deliberadamente mas invasiva que el resto del
monitor (identifica con quien se comunica alguien, no solo que tiempo
paso en una app), y existe especificamente para ese caso de uso. Sin la
extension instalada, WhatsApp Web se sigue registrando igual que
cualquier otro sitio (solo tiempo de uso).

## Base de datos

SQLite en `%ProgramData%\AppUsageMonitor\usage.db`, compartida entre el
motor de deteccion (que escribe) y el dashboard (que lee). Tabla
`UsoAplicaciones`:

| Columna          | Tipo    | Descripcion                          |
|------------------|---------|---------------------------------------|
| Id               | INTEGER | Clave primaria autoincremental        |
| Usuario          | TEXT    | Usuario de Windows                    |
| Proceso          | TEXT    | Nombre del proceso (`chrome.exe`)     |
| Aplicacion       | TEXT    | Nombre visible de la aplicacion       |
| Fecha            | TEXT    | Fecha de inicio de la sesion          |
| HoraInicio       | TEXT    | Fecha y hora de inicio                |
| HoraFin          | TEXT    | Fecha y hora de fin (NULL si abierta) |
| DuracionSegundos | INTEGER | Tiempo activo (en primer plano) en segundos |
| Estado           | TEXT    | `Abierto` / `Cerrado`                 |
| Url              | TEXT    | Link exacto, solo para sitios web rastreados (NULL para el resto) |

El registro de diagnostico del motor de deteccion (no es un servicio de
Windows, asi que no usa el Visor de eventos) queda en
`%ProgramData%\AppUsageMonitor\logs\monitor.log`.

## Requisitos para compilar

- Windows 10/11 (el motor de deteccion y el dashboard usan APIs de
  Windows: WPF, WinForms para el icono de bandeja).
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- Visual Studio 2022 (17.8+) o `dotnet` CLI.
- La primera vez, `dotnet` necesita una fuente de NuGet configurada para
  descargar los paquetes. Si `dotnet nuget list source` no muestra nada,
  agregala con `dotnet nuget add source https://api.nuget.org/v3/index.json -n nuget.org`.

## Compilar

```powershell
dotnet restore AppUsageMonitor.sln
dotnet build AppUsageMonitor.sln -c Release
```

O abrir `AppUsageMonitor.sln` en Visual Studio y compilar la solucion.

## Publicar e instalar (equipo destino)

Ver instrucciones detalladas en [`installer/README.md`](installer/README.md).
Resumen:

```powershell
cd installer
.\publish-all.ps1                      # genera los ejecutables
.\install-monitor-task.ps1             # como Administrador: registra la tarea (auto-inicio, arranca ya)
.\install-dashboard-autostart.ps1      # opcional: dashboard minimizado al iniciar sesion
```

Para ejecutar el dashboard manualmente sin instalar el auto-inicio, basta con
abrir `publish\Dashboard\AppUsageMonitor.Dashboard.exe`.

Si necesitas ver el contacto activo de WhatsApp Web (ver seccion de
privacidad arriba), instala tambien la extension de `browser-extension/`
siguiendo su propio README.

## Desinstalar

```powershell
cd installer
.\uninstall-monitor-task.ps1           # como Administrador
.\uninstall-dashboard-autostart.ps1
```

El historial (`usage.db`) no se borra al desinstalar.

## Uso del Dashboard

- **Panel principal**: tiempo total de uso hoy, aplicaciones usadas hoy,
  programas abiertos ahora mismo, sesiones del dia, ultima actividad, y un
  grafico de barras con las aplicaciones mas usadas del dia.
- **Historial y reportes**: filtros rapidos (Hoy / Ayer / Esta semana /
  Este mes), rango de fechas personalizado, usuario especifico y programa
  especifico; tabla de resultados (Usuario, Programa, Inicio, Fin,
  Duracion, Estado) y exportacion a CSV o Excel.
- **Que se monitorea**: declaracion clara de que datos se registran y
  cuales explicitamente no.
- El dashboard se minimiza a la bandeja del sistema en lugar de cerrarse; el
  icono de la bandeja permite reabrir el panel o salir por completo.

## Limitaciones conocidas

- El motor de deteccion corre por sesion de usuario (ver seccion de
  arquitectura arriba): en un equipo con Escritorio Remoto/varias sesiones
  simultaneas, cada sesion tiene su propia instancia y solo ve sus propias
  ventanas, que es el comportamiento esperado.
- El sondeo (cada 5 segundos por defecto, configurable en
  `appsettings.json`, clave `Monitoring:PollIntervalSeconds`) implica que
  una apertura/cierre muy breve (menor al intervalo) podria no
  registrarse; bajar el intervalo aumenta precision a costa de mas uso de
  CPU.
- Requiere el .NET 8 Desktop Runtime en el equipo destino si se publica sin
  `-SelfContained`.
