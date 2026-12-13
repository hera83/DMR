using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Logs;

[Description("Filtre og paging til søgning i loggen. Alle filtre er valgfrie og kombineres med AND.")]
public class SearchLogsRequestDto
{
    [Description("Kun linjer med præcis dette level: Verbose, Debug, Information, Warning, Error eller Fatal.")]
    [StringLength(20, ErrorMessage = "Level må højst være {1} tegn.")]
    public string? Level { get; set; }

    [Description("Kun linjer, hvor beskeden indeholder denne tekst.")]
    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string? Text { get; set; }

    [Description("Kun linjer fra og med dette tidspunkt (UTC, ISO 8601).")]
    public DateTime? FromUtc { get; set; }

    [Description("Kun linjer før dette tidspunkt (UTC, ISO 8601).")]
    public DateTime? ToUtc { get; set; }

    [Description("Sidenummer. Starter ved 1.")]
    [Range(1, int.MaxValue, ErrorMessage = "Page skal være mindst 1.")]
    public int Page { get; set; } = 1;

    [Description("Antal linjer pr. side, fra 1 til 500.")]
    [Range(1, 500, ErrorMessage = "PageSize skal være mellem {1} og {2}.")]
    public int PageSize { get; set; } = 50;
}
