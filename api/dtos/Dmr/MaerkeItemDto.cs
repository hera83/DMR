using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Ét mærke i mærkelisten med antal køretøjer. Stavemåder, der kun adskiller sig ved store og små bogstaver, er samlet.")]
public class MaerkeItemDto
{
    [Description("Mærket, som det står i eksporten, fx VOLKSWAGEN. Brug det som maerkeNavn i GetAll.")]
    public string MaerkeNavn { get; set; } = string.Empty;

    [Description("Antal køretøjer med mærket i alt, uanset status (også afmeldte, skrottede og eksporterede).")]
    public int VehicleCount { get; set; }

    [Description("Antal køretøjer med mærket og status Registreret, dvs. dem, der er indregistreret nu.")]
    public int RegisteredCount { get; set; }
}
