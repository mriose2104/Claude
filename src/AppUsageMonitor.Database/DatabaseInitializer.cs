using Microsoft.Data.Sqlite;

namespace AppUsageMonitor.Database;

/// <summary>
/// Crea el archivo de base de datos y la tabla UsoAplicaciones si no existen.
/// Es seguro llamarlo en cada arranque del servicio o del dashboard.
/// </summary>
public static class DatabaseInitializer
{
    public static void EnsureCreated(string dbPath)
    {
        var directory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var connection = new SqliteConnection(DatabasePathProvider.BuildConnectionString(dbPath));
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS UsoAplicaciones (
                Id                INTEGER PRIMARY KEY AUTOINCREMENT,
                Usuario           TEXT NOT NULL,
                Proceso           TEXT NOT NULL,
                Aplicacion        TEXT NOT NULL,
                Fecha             TEXT NOT NULL,
                HoraInicio        TEXT NOT NULL,
                HoraFin           TEXT NULL,
                DuracionSegundos  INTEGER NOT NULL DEFAULT 0,
                Estado            TEXT NOT NULL DEFAULT 'Abierto',
                Url               TEXT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_UsoAplicaciones_Fecha ON UsoAplicaciones(Fecha);
            CREATE INDEX IF NOT EXISTS IX_UsoAplicaciones_Usuario ON UsoAplicaciones(Usuario);
            CREATE INDEX IF NOT EXISTS IX_UsoAplicaciones_Aplicacion ON UsoAplicaciones(Aplicacion);
            CREATE INDEX IF NOT EXISTS IX_UsoAplicaciones_Estado ON UsoAplicaciones(Estado);
            """;
        command.ExecuteNonQuery();

        EnsureUrlColumn(connection);
    }

    /// <summary>
    /// Migracion segura para bases de datos creadas antes de que existiera
    /// la columna Url (link exacto para sitios web rastreados). No afecta
    /// instalaciones nuevas, donde la tabla ya se crea con la columna.
    /// </summary>
    private static void EnsureUrlColumn(SqliteConnection connection)
    {
        using var check = connection.CreateCommand();
        check.CommandText = "PRAGMA table_info(UsoAplicaciones);";
        using var reader = check.ExecuteReader();

        var tieneColumnaUrl = false;
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), "Url", StringComparison.OrdinalIgnoreCase))
            {
                tieneColumnaUrl = true;
                break;
            }
        }
        reader.Close();

        if (tieneColumnaUrl) return;

        using var alter = connection.CreateCommand();
        alter.CommandText = "ALTER TABLE UsoAplicaciones ADD COLUMN Url TEXT NULL;";
        alter.ExecuteNonQuery();
    }
}
