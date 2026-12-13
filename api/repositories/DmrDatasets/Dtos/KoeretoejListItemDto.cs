namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>One row in a search result: the columns that tell vehicles apart. <c>GetVehicleByKoeretoejIdentAsync</c>
/// has the rest.</summary>
public class KoeretoejListItemDto
{
    public string KoeretoejIdent { get; set; } = string.Empty;
    public string? RegistreringNummer { get; set; }
    public string? StelNummer { get; set; }
    public string? KoeretoejArtNavn { get; set; }
    public string? MaerkeNavn { get; set; }
    public string? ModelNavn { get; set; }
    public string? VariantNavn { get; set; }
    public long? ModelAar { get; set; }
    public string? FarveNavn { get; set; }
    public string? FoersteRegistreringDato { get; set; }
    public string? Status { get; set; }
    public string? StatusDato { get; set; }
    public string? RegistreringNummerUdloebDato { get; set; }
}
