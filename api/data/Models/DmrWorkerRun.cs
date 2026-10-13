namespace api.Data.Models;

/// <summary>
/// One run of the DMR ingest (<c>DmrIngestManager.RunAsync</c>). Inserted when the run starts
/// (<see cref="EntityBase.CreatedAt"/> is the start time) and completed when it ends, so a run that is still
/// going — or crashed — is visible as <see cref="CompletedAt"/> == null.
/// </summary>
public class DmrWorkerRun : EntityBase
{
    /// <summary>Null while the run is in progress.</summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>Null while in progress (or if the run was cancelled by shutdown).</summary>
    public bool? Succeeded { get; set; }

    public string? ErrorMessage { get; set; }

    /// <summary>Outcome of a successful run, e.g. "Database is up to date.".</summary>
    public string? Message { get; set; }

    /// <summary>Newest file seen on the FTP server during the run. Null if the listing failed or was empty.</summary>
    public string? SourceFileName { get; set; }

    public DateTime? SourceFileModifiedAt { get; set; }
}
