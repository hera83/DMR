using System.Diagnostics;
using Microsoft.Data.Sqlite;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>Adds the search index and the brand summary (<see cref="DmrDatasetSchema.MaerkeOversigtTable"/>) that dataset
/// files built by earlier versions lack. The only write to a dataset file after its import.</summary>
public partial class DmrDatasetRepository
{
    /// <summary>
    /// How long a statement here waits for a lock before it fails. Microsoft.Data.Sqlite retries a busy statement until
    /// the command timeout. Lookups hold their locks for milliseconds, so this is only ever a short wait.
    /// </summary>
    private const int EnsureIndexesBusyTimeoutSeconds = 60;

    public async Task<bool> EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        var dataset = await GetLatestAsync(cancellationToken);
        if (dataset is null)
        {
            return false;
        }

        var databasePath = GetDatabasePath(dataset.DatabaseFileName);
        if (!File.Exists(databasePath))
        {
            return false;
        }

        // Pooling=False for the same reason as lookups: PruneAsync must be able to delete the file later.
        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false,
            DefaultTimeout = EnsureIndexesBusyTimeoutSeconds
        }.ToString());
        await connection.OpenAsync(cancellationToken);

        var hasSearchIndex = await SchemaObjectExistsAsync(connection, "index", SearchIndexName, cancellationToken);
        var hasMaerkeOversigt = await SchemaObjectExistsAsync(connection, "table", MaerkeOversigtTable, cancellationToken);
        if (hasSearchIndex && hasMaerkeOversigt)
        {
            return false;
        }

        // Lookups must keep working during the build (a minute or two on 13 million rows). In rollback-journal mode
        // (how imports leave the file) the writer takes an exclusive lock as soon as its page cache spills, and every
        // lookup would wait until the commit. In WAL mode readers go on reading the file as it was until the commit.
        var journalMode = await ExecuteScalarAsync(connection, "PRAGMA journal_mode = WAL;", cancellationToken) as string;
        if (!string.Equals(journalMode, "wal", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Could not switch DMR dataset {DatabaseFileName} to WAL (journal mode is {JournalMode}); the search index and brand summary are built on a later run.",
                dataset.DatabaseFileName, journalMode);
            return false;
        }

        await ExecuteScalarAsync(connection, "PRAGMA threads = 4;", cancellationToken);
        if (!hasSearchIndex)
        {
            logger.LogInformation("DMR dataset {DatabaseFileName} has no search index; building {IndexName}.", dataset.DatabaseFileName, SearchIndexName);
            var stopwatch = Stopwatch.StartNew();
            await ExecuteScalarAsync(connection, CreateSearchIndexSql, cancellationToken);
            logger.LogInformation("Built {IndexName} on DMR dataset {DatabaseFileName} in {Duration}.", SearchIndexName, dataset.DatabaseFileName, stopwatch.Elapsed);
        }

        if (!hasMaerkeOversigt)
        {
            // CREATE and INSERT in one transaction: GetMaerkerAsync uses the table as soon as it exists, so it must
            // never see it empty. Until the commit it computes the summary on the fly.
            logger.LogInformation("DMR dataset {DatabaseFileName} has no brand summary; building {Table}.", dataset.DatabaseFileName, MaerkeOversigtTable);
            var stopwatch = Stopwatch.StartNew();
            await using (var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken))
            {
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = CreateMaerkeOversigtSql;
                await command.ExecuteNonQueryAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            logger.LogInformation("Built {Table} on DMR dataset {DatabaseFileName} in {Duration}.", MaerkeOversigtTable, dataset.DatabaseFileName, stopwatch.Elapsed);
        }

        await ExecuteScalarAsync(connection, "PRAGMA wal_checkpoint(TRUNCATE);", cancellationToken);

        // Back to the journal mode a fresh import has, so every dataset file looks the same. Not worth failing over:
        // a file in WAL mode serves lookups just as well, and DeleteDatabaseFiles already removes -wal/-shm.
        try
        {
            await ExecuteScalarAsync(connection, "PRAGMA journal_mode = DELETE;", cancellationToken);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is SQLitePCL.raw.SQLITE_BUSY or SQLitePCL.raw.SQLITE_LOCKED)
        {
            logger.LogWarning(ex, "DMR dataset {DatabaseFileName} stays in WAL mode: lookups kept it busy.", dataset.DatabaseFileName);
        }

        return true;
    }

    private static async Task<bool> SchemaObjectExistsAsync(SqliteConnection connection, string type, string name, CancellationToken cancellationToken) =>
        await ExecuteScalarAsync(connection, "SELECT COUNT(*) FROM sqlite_master WHERE type = @type AND name = @name;",
            cancellationToken, ("@type", type), ("@name", name)) is long count && count > 0;

    private static async Task<object?> ExecuteScalarAsync(
        SqliteConnection connection,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await command.ExecuteScalarAsync(cancellationToken);
    }
}
