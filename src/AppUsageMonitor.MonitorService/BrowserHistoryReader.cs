using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace AppUsageMonitor.MonitorService;

/// <summary>
/// Consulta el historial local de Chrome/Edge (el archivo "History" que ya
/// guardan en el disco de este equipo) para saber el dominio y el link
/// exacto de la pagina visitada mas recientemente.
///
/// Con Monitoring:RastrearTodosLosSitios=true (configuracion explicita del
/// usuario) se registra el dominio de CUALQUIER pagina visitada, no solo
/// los que estan en Monitoring:SitiosWeb; ese diccionario entonces solo
/// sirve para darle un nombre lindo a los dominios conocidos (ej.
/// "YouTube" en vez de "youtube.com"), el resto se muestra con su dominio
/// tal cual (ej. "netflix.com"). Con RastrearTodosLosSitios=false, solo se
/// registran los dominios que esten explicitamente en esa lista.
///
/// El link exacto solo es util en sitios que realmente cambian de URL por
/// pantalla (ej. YouTube: .../watch?v=...). Apps de una sola pagina como
/// Gmail o WhatsApp Web casi no cambian su URL al cambiar de correo/chat,
/// asi que para esos el link va a quedar casi siempre en su URL base.
///
/// Limitacion conocida: el historial solo se actualiza al navegar a una
/// pagina, no al cambiar entre pestanas ya cargadas, asi que con varias
/// pestanas abiertas puede quedarse con el dominio/link de la ultima que
/// se cargo de verdad en vez de la que esta visible en este momento.
/// </summary>
public class BrowserHistoryReader
{
    private readonly ILogger _logger;

    private static readonly Dictionary<string, string> HistoryPathPorProceso = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = @"Google\Chrome\User Data\Default\History",
        ["msedge"] = @"Microsoft\Edge\User Data\Default\History",
    };

    public BrowserHistoryReader(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Devuelve el sitio a registrar (nombre a mostrar + link exacto) para
    /// el dominio visitado mas recientemente en ese navegador, o null si no
    /// aplica (no es un navegador reconocido, no se pudo leer el historial,
    /// o -con RastrearTodosLosSitios=false- el dominio no esta en la lista).
    /// </summary>
    public SitioDetectado? GetSitioActivo(string processName, IReadOnlyDictionary<string, string> sitiosWeb, bool rastrearTodosLosSitios)
    {
        if (!rastrearTodosLosSitios && sitiosWeb.Count == 0) return null;
        if (!HistoryPathPorProceso.TryGetValue(processName, out var relativePath)) return null;

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var historyPath = Path.Combine(localAppData, relativePath);
        if (!File.Exists(historyPath)) return null;

        var tempCopy = Path.Combine(Path.GetTempPath(), $"appusagemonitor_history_{Guid.NewGuid():N}.db");
        try
        {
            // El navegador tiene el archivo abierto; se copia para leerlo
            // sin pelear por el lock, y se borra la copia enseguida.
            File.Copy(historyPath, tempCopy, overwrite: true);

            using var connection = new SqliteConnection($"Data Source={tempCopy};Mode=ReadOnly");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "SELECT url FROM urls ORDER BY last_visit_time DESC LIMIT 1;";
            var url = command.ExecuteScalar() as string;
            if (string.IsNullOrWhiteSpace(url)) return null;

            var host = new Uri(url).Host;
            if (host.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                host = host["www.".Length..];
            }

            foreach (var (dominio, etiqueta) in sitiosWeb)
            {
                if (host.Equals(dominio, StringComparison.OrdinalIgnoreCase) ||
                    host.EndsWith("." + dominio, StringComparison.OrdinalIgnoreCase))
                {
                    return new SitioDetectado(etiqueta, url);
                }
            }

            return rastrearTodosLosSitios ? new SitioDetectado(host, url) : null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "No se pudo leer el historial de {Proceso}", processName);
            return null;
        }
        finally
        {
            try { File.Delete(tempCopy); } catch { /* nada que hacer si no se pudo borrar la copia temporal */ }
        }
    }
}

public sealed record SitioDetectado(string Etiqueta, string Url);
