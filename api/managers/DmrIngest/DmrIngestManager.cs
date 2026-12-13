using api.Managers.DmrIngest.Interfaces;
using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Interfaces;
using api.Repositories.DmrWorkerRuns.Dtos;
using api.Repositories.DmrWorkerRuns.Interfaces;
using api.Services.Ftp.Dtos.Files;
using api.Services.Ftp.Interfaces;

namespace api.Managers.DmrIngest;

public class DmrIngestManager(
    IFtpService ftpService,
    IDmrDatasetRepository dmrDatasetRepository,
    IDmrWorkerRunRepository dmrWorkerRunRepository,
    ILogger<DmrIngestManager> logger) : IDmrIngestManager
{
    /// <summary>Remote FTP directory the Motorstyrelsen export lands in.</summary>
    private const string RemoteDirectory = "ESStatistikListeModtag";

    /// <summary>How many datasets (rows + files) to keep.</summary>
    private const int MaxRetainedDatasets = 2;

    public Task<bool> HasSucceededSinceAsync(DateTime since, CancellationToken cancellationToken = default) =>
        dmrWorkerRunRepository.HasSucceededSinceAsync(since, cancellationToken);

    /// <summary>
    /// Adds the search index and brand summary a dataset file built by an earlier version lacks (see
    /// DmrDatasetRepository.EnsureIndexesAsync). A failure is logged and swallowed: lookups work without them (a search
    /// on make and the brand list are just slow), the next import has them anyway, and the worker must still go on to
    /// its ingest run.
    /// </summary>
    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dmrDatasetRepository.EnsureIndexesAsync(cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "DMR ingest: could not add the search index or brand summary to the current dataset; retrying on the next run.");
        }
    }

    public async Task<bool> RunAsync(CancellationToken cancellationToken = default)
    {
        var run = await dmrWorkerRunRepository.StartAsync(cancellationToken);
        var outcome = new CompleteDmrWorkerRunDto();
        logger.LogInformation("DMR ingest run {RunId} started.", run.Id);

        try
        {
            var latestFile = (await ftpService.ListFilesAsync(RemoteDirectory, cancellationToken))
                .Where(x => !x.IsDirectory)
                .OrderByDescending(x => x.ModifiedAt)
                .FirstOrDefault();
            if (latestFile is null)
            {
                logger.LogWarning("DMR ingest: no files found in FTP directory {RemoteDirectory}.", RemoteDirectory);
                outcome.Succeeded = false;
                outcome.ErrorMessage = "No files found in FTP directory.";
                return false;
            }

            outcome.SourceFileName = latestFile.Name;
            outcome.SourceFileModifiedAt = latestFile.ModifiedAt;

            if (await IsAlreadyImportedAsync(latestFile, cancellationToken))
            {
                logger.LogInformation("DMR ingest: newest FTP file {FileName} is already imported; database is up to date.", latestFile.Name);
                outcome.Succeeded = true;
                outcome.Message = "Database is up to date.";
                return true;
            }

            logger.LogInformation("DMR ingest: downloading {FileName}.", latestFile.Name);
            var download = await ftpService.DownloadFileAsync(new DownloadFileRequestDto { RemotePath = latestFile.FullPath }, cancellationToken);
            logger.LogInformation("DMR ingest: downloaded {FileName} ({SizeBytes} bytes).", latestFile.Name, download.SizeBytes);

            var import = await dmrDatasetRepository.ImportAsync(new ImportDmrDatasetDto
            {
                ZipPath = download.LocalPath,
                SourceFileName = latestFile.Name,
                // Without a server-reported date there is nothing better to record than "now".
                SourceFileModifiedAt = latestFile.ModifiedAt ?? DateTime.UtcNow
            }, cancellationToken);
            logger.LogInformation(
                "DMR ingest: imported {RecordsImported} vehicle(s) ({DuplicateRecords} duplicate record(s) resolved, {RecordsSkipped} skipped) into {DatabaseFileName} in {Duration}.",
                import.RecordsImported, import.DuplicateRecords, import.RecordsSkipped, import.Dataset.DatabaseFileName, import.Duration);

            var pruned = await dmrDatasetRepository.PruneAsync(MaxRetainedDatasets, cancellationToken);
            if (pruned > 0)
            {
                logger.LogInformation("DMR ingest: pruned {Count} old dataset(s).", pruned);
            }

            outcome.Succeeded = true;
            outcome.Message = $"Ingested new dataset from '{latestFile.Name}'.";
            return true;
        }
        // Only our own token means shutdown. An OperationCanceledException from a timeout inside FTP or SQLite is a
        // failed run and must be recorded as one.
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "DMR ingest run {RunId} failed.", run.Id);
            outcome.Succeeded = false;
            outcome.ErrorMessage = ex.Message;
            return false;
        }
        finally
        {
            // CancellationToken.None: the outcome must be written even when shutdown interrupted the run.
            await dmrWorkerRunRepository.CompleteAsync(run.Id, outcome, CancellationToken.None);
        }
    }

    /// <summary>
    /// Same name and modified date as the newest dataset means the file was already imported. Without a
    /// server-reported date there is no safe way to tell, so it is downloaded again.
    /// </summary>
    private async Task<bool> IsAlreadyImportedAsync(FileDto latestFile, CancellationToken cancellationToken)
    {
        if (latestFile.ModifiedAt is null)
        {
            return false;
        }

        var latestDataset = await dmrDatasetRepository.GetLatestAsync(cancellationToken);
        return latestDataset is not null
            && latestDataset.SourceFileName == latestFile.Name
            && latestDataset.SourceFileModifiedAt == latestFile.ModifiedAt.Value;
    }
}
