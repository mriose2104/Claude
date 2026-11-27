using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AppUsageMonitor.MonitorService;

/// <summary>
/// Pequeno servidor HTTP local (solo accesible desde este mismo equipo,
/// "localhost") que recibe el nombre del contacto/chat activo de WhatsApp
/// Web desde la extension de navegador (ver browser-extension/ en el
/// repositorio). No recibe ni guarda el contenido de ningun mensaje, solo
/// el nombre que la extension ya ve en pantalla (el encabezado del chat
/// abierto).
///
/// Si no llega una actualizacion nueva en 15 segundos (por ejemplo, se
/// cerro el chat, se cambio de pestana, o la extension no esta instalada),
/// ContactoActivo vuelve a ser null.
/// </summary>
public sealed class WhatsAppContactListener : IDisposable
{
    public const int Port = 58431;

    private readonly HttpListener _listener = new();
    private readonly ILogger _logger;
    private readonly object _lock = new();
    private string? _contacto;
    private DateTime _ultimaActualizacion = DateTime.MinValue;
    private bool _iniciado;

    public WhatsAppContactListener(ILogger logger)
    {
        _logger = logger;
        _listener.Prefixes.Add($"http://localhost:{Port}/");
    }

    public void Start()
    {
        try
        {
            _listener.Start();
            _iniciado = true;
            _ = Task.Run(EscucharAsync);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo iniciar el receptor local de contacto de WhatsApp (puerto {Puerto}).", Port);
        }
    }

    /// <summary>Contacto/chat activo reportado recientemente por la extension, o null si no hay uno vigente.</summary>
    public string? ContactoActivo
    {
        get
        {
            lock (_lock)
            {
                return (DateTime.Now - _ultimaActualizacion) < TimeSpan.FromSeconds(15) ? _contacto : null;
            }
        }
    }

    private async Task EscucharAsync()
    {
        while (_iniciado)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception)
            {
                break;
            }

            _ = Task.Run(() => Atender(context));
        }
    }

    private void Atender(HttpListenerContext context)
    {
        try
        {
            context.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            context.Response.Headers.Add("Access-Control-Allow-Methods", "POST, OPTIONS");
            context.Response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");
            // Chrome bloquea por defecto que una pagina web (origen publico)
            // llame a una direccion "loopback" como localhost ("Private
            // Network Access"), a menos que el servidor lo autorice
            // explicitamente con este header en la respuesta del preflight.
            context.Response.Headers.Add("Access-Control-Allow-Private-Network", "true");

            if (context.Request.HttpMethod == "OPTIONS")
            {
                context.Response.StatusCode = 204;
                return;
            }

            if (context.Request.HttpMethod == "POST" && context.Request.Url?.AbsolutePath == "/whatsapp-contacto")
            {
                using var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding);
                var cuerpo = reader.ReadToEnd();
                var contacto = ExtraerContacto(cuerpo);

                if (!string.IsNullOrWhiteSpace(contacto))
                {
                    lock (_lock)
                    {
                        _contacto = contacto.Trim();
                        _ultimaActualizacion = DateTime.Now;
                    }
                }

                context.Response.StatusCode = 200;
            }
            else
            {
                context.Response.StatusCode = 404;
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Error atendiendo una solicitud del receptor de contacto de WhatsApp.");
        }
        finally
        {
            try { context.Response.Close(); } catch { /* nada que hacer */ }
        }
    }

    private static string? ExtraerContacto(string cuerpoJson)
    {
        try
        {
            using var documento = JsonDocument.Parse(cuerpoJson);
            return documento.RootElement.TryGetProperty("contacto", out var valor) ? valor.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        _iniciado = false;
        try { _listener.Stop(); } catch { /* nada que hacer */ }
        try { _listener.Close(); } catch { /* nada que hacer */ }
    }
}
