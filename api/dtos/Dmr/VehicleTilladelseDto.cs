namespace api.Dtos.Dmr;

/// <summary>A permit on the vehicle.</summary>
public class VehicleTilladelseDto
{
    public string? GyldigFra { get; set; }
    public string? Kommentar { get; set; }
    public long? TypeNummer { get; set; }
    public string? TypeNavn { get; set; }

    /// <summary>When this permit references another vehicle (e.g. a coupled trailer), that vehicle's
    /// <c>KoeretoejIdent</c>.</summary>
    public string? DetaljeReferenceKoeretoejIdent { get; set; }
}
