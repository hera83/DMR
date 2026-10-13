namespace api.Repositories.DmrDatasets.Dtos;

public class DmrDatasetImportResultDto
{
    public DmrDatasetDto Dataset { get; set; } = new();

    /// <summary>Vehicles in the new dataset, one per KoeretoejIdent.</summary>
    public int RecordsImported { get; set; }

    /// <summary>Extra records for a KoeretoejIdent already in the export (a leased vehicle has one per leasing period).
    /// Only the one with the latest leasing start is kept.</summary>
    public int DuplicateRecords { get; set; }

    /// <summary>Records skipped because they had no KoeretoejIdent or a value that didn't fit its column. A skip never aborts the import.</summary>
    public int RecordsSkipped { get; set; }

    public TimeSpan Duration { get; set; }
}
