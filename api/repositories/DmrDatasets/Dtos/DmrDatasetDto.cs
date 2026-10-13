namespace api.Repositories.DmrDatasets.Dtos;

public class DmrDatasetDto
{
    public Guid Id { get; set; }
    public string SourceFileName { get; set; } = string.Empty;
    public DateTime SourceFileModifiedAt { get; set; }
    public string DatabaseFileName { get; set; } = string.Empty;

    /// <summary>When the dataset was registered, right after the conversion succeeded.</summary>
    public DateTime CreatedAt { get; set; }
}
