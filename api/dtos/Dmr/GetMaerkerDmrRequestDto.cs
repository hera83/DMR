using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Dmr;

[Description("Filter og paging til mærkelisten. Uden maerkeNavn returneres alle mærker.")]
public class GetMaerkerDmrRequestDto
{
    [Description("Kun mærker, der starter med denne tekst, fx volks eller merc. Store og små bogstaver er ligegyldige (gælder kun a-z). Udelad for alle mærker.")]
    [StringLength(100, ErrorMessage = "MaerkeNavn må højst være {1} tegn.")]
    public string? MaerkeNavn { get; set; }

    [Description("Sidenummer. Starter ved 1.")]
    [Range(1, int.MaxValue, ErrorMessage = "Page skal være mindst 1.")]
    public int Page { get; set; } = 1;

    [Description("Antal mærker pr. side, fra 1 til 500.")]
    [Range(1, 500, ErrorMessage = "PageSize skal være mellem {1} og {2}.")]
    public int PageSize { get; set; } = 100;
}
