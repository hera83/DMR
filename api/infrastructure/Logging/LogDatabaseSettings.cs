namespace api.Infrastructure.Logging;

/// <summary>Where the Serilog SQLite sink writes. Registered as a singleton in Program.cs.</summary>
public class LogDatabaseSettings
{
    /// <summary>Absolute path to <c>app_dbs/log.db</c>, built from ContentRootPath.</summary>
    public string DatabasePath { get; init; } = string.Empty;

    public string TableName { get; init; } = "Logs";

    /// <summary>LogCleanupWorker trims the oldest rows once the file grows past this (1 GiB).</summary>
    public long MaxSizeBytes { get; init; } = 1L * 1024 * 1024 * 1024;
}
