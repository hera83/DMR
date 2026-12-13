using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Køretøjet og oplysninger om det datasæt, svaret kommer fra.")]
public class GetVehicleDmrResponseDto
{
    [Description("Navnet på Motorstyrelsens eksportfil, som datasættet er bygget af.")]
    public string DatasetSourceFileName { get; set; } = string.Empty;

    [Description("Hvornår Motorstyrelsen lagde eksporten på FTP (UTC). Viser, hvor friske dataene er.")]
    public DateTime DatasetSourceFileModifiedAt { get; set; }

    [Description("Hvornår datasættet blev indlæst på serveren (UTC).")]
    public DateTime DatasetCreatedAt { get; set; }

    [Description("Køretøjet med alle felter fra eksporten.")]
    public VehicleDto Vehicle { get; set; } = new();
}
