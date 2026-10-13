namespace api.Repositories.DmrDatasets.Dtos;

public class DmrDatasetImportResultDto
{
    public DmrDatasetDto Dataset { get; set; } = new();
    public int RecordsImported { get; set; }

    /// <summary>Vehicles skipped because they had no KoeretoejIdent or failed to parse/write. A skip never aborts the import.</summary>
    public int RecordsSkipped { get; set; }

    public TimeSpan Duration { get; set; }
}
