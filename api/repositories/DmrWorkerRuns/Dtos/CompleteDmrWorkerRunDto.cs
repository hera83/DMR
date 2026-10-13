namespace api.Repositories.DmrWorkerRuns.Dtos;

public class CompleteDmrWorkerRunDto
{
    /// <summary>Null if the run was cancelled by shutdown before it finished.</summary>
    public bool? Succeeded { get; set; }

    public string? ErrorMessage { get; set; }
    public string? Message { get; set; }
    public string? SourceFileName { get; set; }
    public DateTime? SourceFileModifiedAt { get; set; }
}
