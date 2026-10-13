namespace api.Dtos.Health;

/// <summary>How old the newest DMR dataset is, measured on the source file's FTP modified date.</summary>
public class DmrDataFreshnessDto
{
    public string Status { get; set; } = string.Empty;

    /// <summary>Set when the status is not "Healthy".</summary>
    public string? Message { get; set; }

    public string? SourceFileName { get; set; }
    public DateTime? SourceFileModifiedAt { get; set; }
    public DateTime? DatasetCreatedAt { get; set; }
    public double? AgeInDays { get; set; }

    /// <summary>True only while the very first import is running.</summary>
    public bool IngestInProgress { get; set; }
}
