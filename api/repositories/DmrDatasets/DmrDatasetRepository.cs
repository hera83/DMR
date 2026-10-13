using System.Diagnostics;
using api.Data;
using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Interfaces;
using api.Repositories.DmrDatasets.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// Owns the <c>DmrDatasets</c> table and the dataset files it points at (<c>app_dbs/dmr_&lt;date&gt;.db</c>).
/// See Documents/DmrDatasets.md.
/// </summary>
public partial class DmrDatasetRepository(
    ApiDbContext dbContext,
    IHostEnvironment environment,
    ILogger<DmrDatasetRepository> logger) : IDmrDatasetRepository
{
    private const string DatabaseFileNameDateFormat = "yyyy-MM-dd";

    /// <summary>Suffix of a dataset file while it is being built; it gets its real name only when complete.</summary>
    private const string BuildFileSuffix = ".building";

    public Task<DmrDatasetDto?> GetLatestAsync(CancellationToken cancellationToken = default) =>
        dbContext.DmrDatasets.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(DmrDatasetMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<DmrDatasetImportResultDto> ImportAsync(ImportDmrDatasetDto dto, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        string databaseFileName;
        (int Vehicles, int DuplicateRecords, int RecordsSkipped) counts;
        try
        {
            databaseFileName = GetDatabaseFileName(dto.ZipPath);
            var databasePath = GetDatabasePath(databaseFileName);
            // Built under a temporary name and moved into place only when complete: the current dataset keeps serving
            // lookups during the import, even when it is the same day's file being rebuilt, and a half-built file never
            // carries a dataset's name.
            var buildPath = databasePath + BuildFileSuffix;
            logger.LogInformation("Converting {ZipFileName} into {DatabaseFileName}.", Path.GetFileName(dto.ZipPath), databaseFileName);
            try
            {
                // XmlSerializer and Microsoft.Data.Sqlite are sync APIs and this runs for a long time on the full
                // export — offload it. Never await this from an HTTP request.
                counts = await Task.Run(() => ImportToSqlite(dto.ZipPath, buildPath, dto.MaxRecords, cancellationToken), cancellationToken);
                await ReplaceDatabaseFileAsync(buildPath, databasePath, cancellationToken);
            }
            catch
            {
                DeleteDatabaseFiles(buildPath);
                throw;
            }
        }
        catch (InvalidDataException)
        {
            // The zip itself is damaged (unreadable, bad compressed data or a CRC mismatch). Deleting it makes the next
            // run download it again instead of failing on the same file.
            logger.LogWarning("Deleting {ZipFileName}: the file is damaged.", Path.GetFileName(dto.ZipPath));
            DeleteFile(dto.ZipPath);
            throw;
        }

        stopwatch.Stop();

        // Any older row pointing at the same file name now describes data that was just replaced. Replace it in the
        // same SaveChanges as the new row.
        var superseded = await dbContext.DmrDatasets
            .Where(x => x.DatabaseFileName == databaseFileName)
            .ToListAsync(cancellationToken);
        dbContext.DmrDatasets.RemoveRange(superseded);

        var entity = dto.ToEntity(databaseFileName);
        dbContext.DmrDatasets.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        DeleteFile(dto.ZipPath);

        return new DmrDatasetImportResultDto
        {
            Dataset = entity.ToDto(),
            RecordsImported = counts.Vehicles,
            DuplicateRecords = counts.DuplicateRecords,
            RecordsSkipped = counts.RecordsSkipped,
            Duration = stopwatch.Elapsed
        };
    }

    public async Task<int> PruneAsync(int keep, CancellationToken cancellationToken = default)
    {
        var stale = await dbContext.DmrDatasets
            .OrderByDescending(x => x.CreatedAt)
            .Skip(keep)
            .ToListAsync(cancellationToken);
        if (stale.Count == 0)
        {
            return 0;
        }

        dbContext.DmrDatasets.RemoveRange(stale);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var dataset in stale)
        {
            DeleteDatabaseFiles(GetDatabasePath(dataset.DatabaseFileName));
        }

        return stale.Count;
    }

    private string GetDatabasePath(string databaseFileName) =>
        Path.Combine(environment.ContentRootPath, "app_dbs", databaseFileName);

    /// <summary>
    /// Moves a finished build over <paramref name="databasePath"/>. A file is only replaced when the same day's export
    /// is imported again; a lookup can have that file open for a moment, so this retries briefly.
    /// </summary>
    private static async Task ReplaceDatabaseFileAsync(string buildPath, string databasePath, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                // Files built by earlier versions are in WAL mode; their -wal/-shm must not end up next to the new file.
                File.Delete(databasePath + "-wal");
                File.Delete(databasePath + "-shm");
                File.Move(buildPath, databasePath, overwrite: true);
                return;
            }
            catch (IOException) when (attempt < 5)
            {
                await Task.Delay(TimeSpan.FromSeconds(attempt), cancellationToken);
            }
        }
    }

    /// <summary>A dataset file plus the -wal/-shm files that files built by earlier versions (WAL mode) have.</summary>
    private void DeleteDatabaseFiles(string databasePath)
    {
        DeleteFile(databasePath);
        DeleteFile(databasePath + "-wal");
        DeleteFile(databasePath + "-shm");
    }

    /// <summary>Best-effort: a leftover file is a cheap problem, failing an otherwise good run is not.</summary>
    private void DeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to delete {Path}.", path);
        }
    }
}
