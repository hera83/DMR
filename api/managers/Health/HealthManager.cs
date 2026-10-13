using System.Diagnostics;
using System.Reflection;
using api.Managers.Health.Dtos;
using api.Managers.Health.Interfaces;
using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Interfaces;
using api.Repositories.DmrWorkerRuns.Interfaces;

namespace api.Managers.Health;

public class HealthManager(
    IDmrDatasetRepository dmrDatasetRepository,
    IDmrWorkerRunRepository dmrWorkerRunRepository,
    IHostEnvironment environment,
    ILogger<HealthManager> logger) : IHealthManager
{
    /// <summary>Below this age the data is fresh — comfortably inside Motorstyrelsen's weekly cadence.</summary>
    private const int WarningThresholdDays = 8;

    /// <summary>Two missed weekly updates in a row points at a real problem (the feed or the import).</summary>
    private const int StaleThresholdDays = 14;

    private static readonly DateTime ProcessStartedAt = Process.GetCurrentProcess().StartTime.ToUniversalTime();
    private static readonly string? AssemblyVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString();

    public async Task<HealthDto> CheckAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new HealthDto
        {
            Timestamp = DateTime.UtcNow,
            Environment = environment.EnvironmentName,
            Version = AssemblyVersion,
            UptimeSeconds = (DateTime.UtcNow - ProcessStartedAt).TotalSeconds
        };

        // A health check reports a failing database as Unhealthy instead of throwing — that is its job.
        try
        {
            var latestDataset = await dmrDatasetRepository.GetLatestAsync(cancellationToken);
            result.DmrDataFreshness = await CheckDmrDataFreshnessAsync(latestDataset, cancellationToken);
            result.Status = result.DmrDataFreshness.Status;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Health check failed while reading DMR dataset freshness.");
            result.Status = HealthStatus.Unhealthy;
            result.ErrorMessage = ex.Message;
        }

        stopwatch.Stop();
        result.ResponseTimeMs = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 1);
        return result;
    }

    private async Task<DmrDataFreshnessDto> CheckDmrDataFreshnessAsync(DmrDatasetDto? latestDataset, CancellationToken cancellationToken)
    {
        if (latestDataset is null)
        {
            // A dataset row only exists once an import has fully succeeded, so an empty table plus a run in
            // progress means "first, multi-hour import still running" — expected, not a problem.
            if (await dmrWorkerRunRepository.HasActiveRunAsync(cancellationToken))
            {
                const string inProgressMessage = "Henter data fra Motorregisteret for første gang.";
                logger.LogInformation("Health: {Message}", inProgressMessage);
                return new DmrDataFreshnessDto { Status = HealthStatus.Warning, Message = inProgressMessage, IngestInProgress = true };
            }

            const string noDatasetMessage = "Der er endnu ikke modtaget data fra Motorregisteret.";
            logger.LogWarning("Health: {Message}", noDatasetMessage);
            return new DmrDataFreshnessDto { Status = HealthStatus.Unhealthy, Message = noDatasetMessage };
        }

        var ageInDays = (DateTime.UtcNow - latestDataset.SourceFileModifiedAt).TotalDays;
        var (status, message) = ageInDays switch
        {
            >= StaleThresholdDays => (HealthStatus.Unhealthy, "Forældet data."),
            >= WarningThresholdDays => (HealthStatus.Warning, "Afventer ny data fra Motorregisteret."),
            _ => (HealthStatus.Healthy, (string?)null)
        };

        if (message is not null)
        {
            logger.LogWarning(
                "Health: {Message} Newest DMR dataset ({SourceFileName}) is {AgeInDays:0.0} days old (source file from {SourceFileModifiedAt:yyyy-MM-dd} UTC).",
                message, latestDataset.SourceFileName, ageInDays, latestDataset.SourceFileModifiedAt);
        }

        return new DmrDataFreshnessDto
        {
            Status = status,
            Message = message,
            SourceFileName = latestDataset.SourceFileName,
            SourceFileModifiedAt = latestDataset.SourceFileModifiedAt,
            DatasetCreatedAt = latestDataset.CreatedAt,
            AgeInDays = Math.Round(ageInDays, 1)
        };
    }
}
