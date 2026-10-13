namespace api.Repositories.DmrDatasets.Dtos;

public class ImportDmrDatasetDto
{
    /// <summary>Absolute path to the downloaded export zip. Deleted after a successful import.</summary>
    public string ZipPath { get; set; } = string.Empty;

    public string SourceFileName { get; set; } = string.Empty;
    public DateTime SourceFileModifiedAt { get; set; }

    /// <summary>Optional cap on how many vehicles to import, for a quick smoke test. Null imports everything.</summary>
    public int? MaxRecords { get; set; }
}
