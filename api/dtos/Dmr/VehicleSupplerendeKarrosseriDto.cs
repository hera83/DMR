using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("En supplerende karrosseritype.")]
public class VehicleSupplerendeKarrosseriDto
{
    [Description("Kode for karrosseritypen.")]
    public long? TypeNummer { get; set; }

    [Description("Karrosseritypen.")]
    public string? TypeNavn { get; set; }
}
