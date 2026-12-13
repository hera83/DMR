using api.Infrastructure.Logging;
using Microsoft.Data.Sqlite;

namespace api.BgWorkers;

/// <summary>
/// Keeps <c>log.db</c> under <see cref="LogDatabaseSettings.MaxSizeBytes"/>: every 15 minutes, if the file is
/// too big, deletes the oldest ~10 % of the rows (at least 1000) and runs VACUUM until it fits. Also makes
/// sure the search indexes exist. This and Serilog are the only writers to <c>log.db</c>.
/// </summary>
public class LogCleanupWorker(LogDatabaseSettings settings, ILogger<LogCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);
    private const double DeleteFraction = 0.10;
    private const int MinRowsPerPass = 1000;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                try
                {
                    await CleanupAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Expected on shutdown.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(LogCleanupWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync throws when stoppingToken is cancelled.
        }
    }

    private async Task CleanupAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(settings.DatabasePath))
        {
            return;
        }

        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = settings.DatabasePath,
            Pooling = false
        }.ToString());
        await connection.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, "PRAGMA busy_timeout = 5000;", cancellationToken);

        // The sink creates the table on its first write.
        if (Convert.ToInt32(await ScalarAsync(connection, $"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{settings.TableName}'", cancellationToken)) == 0)
        {
            return;
        }

        // The sink creates no indexes; LogRepository filters and orders by Timestamp and Level.
        await ExecuteAsync(connection, $"CREATE INDEX IF NOT EXISTS IX_{settings.TableName}_Timestamp ON {settings.TableName}(Timestamp)", cancellationToken);
        await ExecuteAsync(connection, $"CREATE INDEX IF NOT EXISTS IX_{settings.TableName}_Level ON {settings.TableName}(Level)", cancellationToken);

        while (new FileInfo(settings.DatabasePath).Length > settings.MaxSizeBytes)
        {
            var rowCount = Convert.ToInt64(await ScalarAsync(connection, $"SELECT COUNT(*) FROM {settings.TableName}", cancellationToken));
            if (rowCount == 0)
            {
                break;
            }

            var toDelete = Math.Max(MinRowsPerPass, (long)(rowCount * DeleteFraction));
            await ExecuteAsync(connection,
                $"DELETE FROM {settings.TableName} WHERE id IN (SELECT id FROM {settings.TableName} ORDER BY id LIMIT {toDelete})",
                cancellationToken);
            await ExecuteAsync(connection, "VACUUM", cancellationToken);
            // In WAL mode VACUUM lands in the -wal file; checkpoint so the main file actually shrinks.
            await ExecuteAsync(connection, "PRAGMA wal_checkpoint(TRUNCATE)", cancellationToken);

            logger.LogWarning("log.db was over {MaxSizeBytes} bytes; deleted the {Count} oldest log rows.", settings.MaxSizeBytes, Math.Min(toDelete, rowCount));
        }
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(cancellationToken);
    }
}
