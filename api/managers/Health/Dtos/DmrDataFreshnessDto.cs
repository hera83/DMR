namespace api.Managers.Health.Dtos;

/// <summary>How old the newest DMR dataset is. See Documents/Health.md for the thresholds and messages.</summary>
public class DmrDataFreshnessDto
{
    public HealthStatus Status { get; set; }

    /// <summary>Set when <see cref="Status"/> is not <see cref="HealthStatus.Healthy"/>.</summary>
    public string? Message { get; set; }

    public string? SourceFileName { get; set; }

    /// <summary>What <see cref="AgeInDays"/> is measured against.</summary>
    public DateTime? SourceFileModifiedAt { get; set; }

    public DateTime? DatasetCreatedAt { get; set; }
    public double? AgeInDays { get; set; }

    /// <summary>True only while the very first import is running (no dataset exists yet).</summary>
    public bool IngestInProgress { get; set; }
}
