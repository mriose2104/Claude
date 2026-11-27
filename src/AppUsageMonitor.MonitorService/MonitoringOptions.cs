namespace AppUsageMonitor.MonitorService;

public class MonitoringOptions
{
    public int PollIntervalSeconds { get; set; } = 5;

    public string[] ExcludedProcessNames { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Sitios web a rastrear por separado cuando Chrome o Edge estan en
    /// primer plano: clave = dominio (ej. "youtube.com"), valor = nombre
    /// a mostrar (ej. "YouTube"). Si RastrearTodosLosSitios es false, un
    /// dominio que no esta aqui no se separa, sigue contando solo como
    /// tiempo de "Google Chrome"/"Microsoft Edge".
    /// </summary>
    public Dictionary<string, string> SitiosWeb { get; set; } = new();

    /// <summary>
    /// Si es true, se registra por separado el dominio de CUALQUIER pagina
    /// visitada en Chrome/Edge (usando el dominio tal cual como nombre si
    /// no esta en SitiosWeb), no solo los de la lista. Decision explicita
    /// del usuario: implica guardar mas detalle de la navegacion.
    /// </summary>
    public bool RastrearTodosLosSitios { get; set; } = false;
}
