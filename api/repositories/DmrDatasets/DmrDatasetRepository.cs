using System.Diagnostics;
using api.Data;
using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Interfaces;
using api.Repositories.DmrDatasets.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// Owns the <c>DmrDatasets</c> table and the dataset files it points at (<c>app_dbs/dmr_&lt;date&gt;.db</c>),
/// plus the scratch folder the export is unpacked into (<c>app_files/DmrImport/</c>). See Documents/DmrDatasets.md.
/// </summary>
public partial class DmrDatasetRepository(
    ApiDbContext dbContext,
    IHostEnvironment environment,
    ILogger<DmrDatasetRepository> logger) : IDmrDatasetRepository
{
    private const string DatabaseFileNameDateFormat = "yyyy-MM-dd";

    public Task<DmrDatasetDto?> GetLatestAsync(CancellationToken cancellationToken = default) =>
        dbContext.DmrDatasets.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(DmrDatasetMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<DmrDatasetImportResultDto> ImportAsync(ImportDmrDatasetDto dto, CancellationToken cancellationToken = default)
    {
        var importDirectory = GetImportDirectory();
        ClearDirectory(importDirectory);

        logger.LogInformation("Unpacking {ZipFileName}.", Path.GetFileName(dto.ZipPath));
        var sourceXmlPath = await Task.Run(() => Unpack(dto.ZipPath, importDirectory), cancellationToken);

        // Named after the source XML's own last-write time (when Motorstyrelsen produced the data), not
        // today, so the file name says which data vintage it holds even if a conversion runs late.
        var databaseFileName = $"dmr_{File.GetLastWriteTime(sourceXmlPath).ToString(DatabaseFileNameDateFormat)}.db";
        var databasePath = GetDatabasePath(databaseFileName);

        // XmlSerializer and Microsoft.Data.Sqlite are sync APIs and this runs for a long time on the full
        // export — offload it. Never await this from an HTTP request.
        var stopwatch = Stopwatch.StartNew();
        var (recordsImported, recordsSkipped) = await Task.Run(
            () => ImportToSqlite(sourceXmlPath, databasePath, dto.MaxRecords, cancellationToken),
            cancellationToken);
        stopwatch.Stop();

        // ImportToSqlite rebuilt the file from scratch, so any older row pointing at the same file now
        // describes stale data. Replace it in the same SaveChanges as the new row.
        var superseded = await dbContext.DmrDatasets
            .Where(x => x.DatabaseFileName == databaseFileName)
            .ToListAsync(cancellationToken);
        dbContext.DmrDatasets.RemoveRange(superseded);

        var entity = dto.ToEntity(databaseFileName);
        dbContext.DmrDatasets.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        ClearDirectory(importDirectory);
        DeleteFile(dto.ZipPath);

        return new DmrDatasetImportResultDto
        {
            Dataset = entity.ToDto(),
            RecordsImported = recordsImported,
            RecordsSkipped = recordsSkipped,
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
            var databasePath = GetDatabasePath(dataset.DatabaseFileName);
            DeleteFile(databasePath);
            DeleteFile(databasePath + "-wal");
            DeleteFile(databasePath + "-shm");
        }

        return stale.Count;
    }

    private string GetDatabasePath(string databaseFileName) =>
        Path.Combine(environment.ContentRootPath, "app_dbs", databaseFileName);

    private string GetImportDirectory() =>
        Path.Combine(environment.ContentRootPath, "app_files", "DmrImport");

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

    /// <summary>Empties the folder but keeps the folder itself and its <c>.gitkeep</c>.</summary>
    private void ClearDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(path).Where(x => Path.GetFileName(x) != ".gitkeep"))
        {
            DeleteFile(file);
        }

        foreach (var directory in Directory.GetDirectories(path))
        {
            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to delete {Path}.", directory);
            }
        }
    }
}
