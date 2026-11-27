namespace AppUsageMonitor.Dashboard;

/// <summary>Fila para la lista "Programas actualmente abiertos" del Panel principal.</summary>
public class ProgramaAbiertoRow
{
    public string Programa { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string Inicio { get; set; } = string.Empty;
    public string Duracion { get; set; } = string.Empty;
}
