using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("En årsag til, at køretøjet er blokeret.")]
public class VehicleBlokeringAarsagDto
{
    [Description("Kode for blokeringsårsagen.")]
    public long? TypeNummer { get; set; }

    [Description("Blokeringsårsagen.")]
    public string? TypeNavn { get; set; }
}
