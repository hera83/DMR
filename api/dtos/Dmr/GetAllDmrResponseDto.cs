using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Én side med køretøjer, der passer til filtrene, og oplysninger om det datasæt, svaret kommer fra.")]
public class GetAllDmrResponseDto
{
    [Description("Navnet på Motorstyrelsens eksportfil, som datasættet er bygget af.")]
    public string DatasetSourceFileName { get; set; } = string.Empty;

    [Description("Hvornår Motorstyrelsen lagde eksporten på FTP (UTC). Viser, hvor friske dataene er.")]
    public DateTime DatasetSourceFileModifiedAt { get; set; }

    [Description("Hvornår datasættet blev indlæst på serveren (UTC).")]
    public DateTime DatasetCreatedAt { get; set; }

    [Description("Køretøjerne på denne side med de felter, der skiller dem ad. Alle felter for ét køretøj hentes med GetById og koeretoejIdent. Søgning på registreringsnummer eller stelnummer: det aktive køretøj først, derefter seneste statusændring. Søgning på mærke: sorteret efter mærke, model, status, art og modelår.")]
    public List<VehicleListItemDto> Items { get; set; } = [];

    [Description("Antal køretøjer i alt, der passer til filtrene, på alle sider.")]
    public int TotalCount { get; set; }

    [Description("Sidenummeret, der blev returneret.")]
    public int Page { get; set; }

    [Description("Antal køretøjer pr. side.")]
    public int PageSize { get; set; }
}
