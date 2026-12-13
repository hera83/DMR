using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Én side af mærkelisten og oplysninger om det datasæt, den kommer fra.")]
public class GetMaerkerDmrResponseDto
{
    [Description("Navnet på Motorstyrelsens eksportfil, som datasættet er bygget af.")]
    public string DatasetSourceFileName { get; set; } = string.Empty;

    [Description("Hvornår Motorstyrelsen lagde eksporten på FTP (UTC). Viser, hvor friske dataene er.")]
    public DateTime DatasetSourceFileModifiedAt { get; set; }

    [Description("Hvornår datasættet blev indlæst på serveren (UTC).")]
    public DateTime DatasetCreatedAt { get; set; }

    [Description("Mærkerne på denne side med flest registrerede køretøjer først, derefter flest i alt og navn.")]
    public List<MaerkeItemDto> Items { get; set; } = [];

    [Description("Antal mærker i alt, der passer til filteret, på alle sider.")]
    public int TotalCount { get; set; }

    [Description("Sidenummeret, der blev returneret.")]
    public int Page { get; set; }

    [Description("Antal mærker pr. side.")]
    public int PageSize { get; set; }
}
