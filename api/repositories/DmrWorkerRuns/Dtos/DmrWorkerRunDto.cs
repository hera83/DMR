namespace api.Repositories.DmrWorkerRuns.Dtos;

public class DmrWorkerRunDto
{
    public Guid Id { get; set; }

    /// <summary>When the run started.</summary>
    public DateTime CreatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }
    public bool? Succeeded { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Message { get; set; }
    public string? SourceFileName { get; set; }
    public DateTime? SourceFileModifiedAt { get; set; }
}
