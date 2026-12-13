using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("En tilladelse på køretøjet.")]
public class VehicleTilladelseDto
{
    [Description("Hvornår tilladelsen gælder fra. Tidspunkt som tekst fra eksporten (fx 2012-06-08T11:48:08.000+02:00).")]
    public string? GyldigFra { get; set; }

    [Description("Fri kommentar til tilladelsen.")]
    public string? Kommentar { get; set; }

    [Description("Kode for tilladelsestypen.")]
    public long? TypeNummer { get; set; }

    [Description("Tilladelsestypen.")]
    public string? TypeNavn { get; set; }

    [Description("koeretoejIdent på et andet køretøj, som tilladelsen henviser til (fx et koblet påhængskøretøj). Ellers null.")]
    public string? DetaljeReferenceKoeretoejIdent { get; set; }
}
