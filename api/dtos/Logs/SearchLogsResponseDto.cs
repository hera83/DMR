using System.ComponentModel;

namespace api.Dtos.Logs;

[Description("Én side af de linjer, der matcher søgningen, med de nyeste først.")]
public class SearchLogsResponseDto
{
    [Description("Linjerne på siden, nyeste først.")]
    public List<LogItemDto> Items { get; set; } = [];

    [Description("Det samlede antal linjer, der matcher søgningen, på alle sider.")]
    public int TotalCount { get; set; }

    [Description("Sidenummeret, der er returneret.")]
    public int Page { get; set; }

    [Description("Antal linjer pr. side, der er brugt (højst 500).")]
    public int PageSize { get; set; }
}
