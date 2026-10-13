namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>A row from the <c>KoeretoejTilladelse</c> table: a permit.</summary>
public class KoeretoejTilladelseDto
{
    public string? GyldigFra { get; set; }
    public string? Kommentar { get; set; }
    public long? TypeNummer { get; set; }
    public string? TypeNavn { get; set; }

    /// <summary>When this permit references another vehicle (e.g. a coupled trailer), that vehicle's
    /// <c>KoeretoejIdent</c> — see <c>VehicleBatchWriter.WriteTilladelseList</c>.</summary>
    public string? DetaljeReferenceKoeretoejIdent { get; set; }
}
