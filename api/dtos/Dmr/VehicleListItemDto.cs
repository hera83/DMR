using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Ét køretøj i et søgeresultat med de felter, der skiller køretøjerne ad. Alle felter hentes med GetById og koeretoejIdent.")]
public class VehicleListItemDto
{
    [Description("Motorstyrelsens faste id for køretøjet. Ændrer sig ikke, når nummerpladen skifter. Brug det med GetById.")]
    public string KoeretoejIdent { get; set; } = string.Empty;

    [Description("Registreringsnummeret (nummerpladen), fx AB12345.")]
    public string? RegistreringNummer { get; set; }

    [Description("Stelnummer (VIN).")]
    public string? StelNummer { get; set; }

    [Description("Køretøjets art, fx Personbil, Varebil eller Motorcykel.")]
    public string? KoeretoejArtNavn { get; set; }

    [Description("Mærket, fx Volkswagen.")]
    public string? MaerkeNavn { get; set; }

    [Description("Modellen, fx Golf.")]
    public string? ModelNavn { get; set; }

    [Description("Varianten, fx 1,4 TSI.")]
    public string? VariantNavn { get; set; }

    [Description("Modelår.")]
    public long? ModelAar { get; set; }

    [Description("Farven, fx Sort.")]
    public string? FarveNavn { get; set; }

    [Description("Første registrering (også i udlandet, hvis køretøjet er importeret). Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? FoersteRegistreringDato { get; set; }

    [Description("Køretøjets status, fx Registreret, Afmeldt, Skrottet eller Eksporteret.")]
    public string? Status { get; set; }

    [Description("Hvornår status sidst ændrede sig. Tidspunkt som tekst fra eksporten (fx 2014-04-15T10:06:01.000+02:00).")]
    public string? StatusDato { get; set; }

    [Description("Hvornår registreringsnummeret udløber. Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? RegistreringNummerUdloebDato { get; set; }
}
