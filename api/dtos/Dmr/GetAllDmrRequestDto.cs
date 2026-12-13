using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Dmr;

[Description("Filtre og paging til søgning efter køretøjer i det nyeste datasæt. Filtrene kombineres med AND. Mindst ét af registreringNummer, stelNummer og maerkeNavn skal være sat, for kun de tre har et indeks. De øvrige filtre indsnævrer det, de tre finder.")]
public class GetAllDmrRequestDto : IValidatableObject
{
    [Description("Alle køretøjer, der har haft præcis dette registreringsnummer (nummerpladen) uden mellemrum, fx AB12345. Store og små bogstaver er ligegyldige. Det aktive køretøj kommer først.")]
    [StringLength(20, ErrorMessage = "RegistreringNummer må højst være {1} tegn.")]
    public string? RegistreringNummer { get; set; }

    [Description("Køretøjer med præcis dette stelnummer (VIN), fx WVWZZZ1KZ8W123456. Det aktive køretøj kommer først.")]
    [StringLength(50, ErrorMessage = "StelNummer må højst være {1} tegn.")]
    public string? StelNummer { get; set; }

    [Description("Mærker, der starter med denne tekst, fx Tesla eller Volks. Store og små bogstaver er ligegyldige (gælder kun a-z).")]
    [StringLength(100, ErrorMessage = "MaerkeNavn må højst være {1} tegn.")]
    public string? MaerkeNavn { get; set; }

    [Description("Modeller, hvis navn indeholder denne tekst, fx Golf. Store og små bogstaver er ligegyldige (gælder kun a-z). Samme model kan stå på flere måder i eksporten (fx både 3 og Model 3).")]
    [StringLength(100, ErrorMessage = "ModelNavn må højst være {1} tegn.")]
    public string? ModelNavn { get; set; }

    [Description("Præcis denne status, fx Registreret, Afmeldt, Skrottet, Oprettet eller Eksporteret. Store og små bogstaver er ligegyldige.")]
    [StringLength(50, ErrorMessage = "Status må højst være {1} tegn.")]
    public string? Status { get; set; }

    [Description("Præcis denne art, fx Personbil, Varebil, Motorcykel, Lastbil eller Påhængsvogn. Store og små bogstaver er ligegyldige (gælder kun a-z).")]
    [StringLength(50, ErrorMessage = "KoeretoejArtNavn må højst være {1} tegn.")]
    public string? KoeretoejArtNavn { get; set; }

    [Description("Kun modelår fra og med dette år, fx 2015.")]
    [Range(1900, 2100, ErrorMessage = "ModelAarFra skal være mellem {1} og {2}.")]
    public int? ModelAarFra { get; set; }

    [Description("Kun modelår til og med dette år, fx 2020.")]
    [Range(1900, 2100, ErrorMessage = "ModelAarTil skal være mellem {1} og {2}.")]
    public int? ModelAarTil { get; set; }

    [Description("Sidenummer. Starter ved 1.")]
    [Range(1, int.MaxValue, ErrorMessage = "Page skal være mindst 1.")]
    public int Page { get; set; } = 1;

    [Description("Antal køretøjer pr. side, fra 1 til 100.")]
    [Range(1, 100, ErrorMessage = "PageSize skal være mellem {1} og {2}.")]
    public int PageSize { get; set; } = 25;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(RegistreringNummer) && string.IsNullOrWhiteSpace(StelNummer) && string.IsNullOrWhiteSpace(MaerkeNavn))
        {
            yield return new ValidationResult(
                "Angiv mindst ét af RegistreringNummer, StelNummer og MaerkeNavn. Kun de tre har et indeks, så uden dem skulle hele registret læses.",
                [nameof(RegistreringNummer), nameof(StelNummer), nameof(MaerkeNavn)]);
        }

        if (ModelAarFra is not null && ModelAarTil is not null && ModelAarFra > ModelAarTil)
        {
            yield return new ValidationResult("ModelAarFra må ikke være større end ModelAarTil.", [nameof(ModelAarFra), nameof(ModelAarTil)]);
        }
    }
}
