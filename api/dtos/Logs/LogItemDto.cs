using System.ComponentModel;

namespace api.Dtos.Logs;

[Description("Én linje fra loggen.")]
public class LogItemDto
{
    [Description("Linjens løbenummer. Højere tal er nyere.")]
    public long Id { get; set; }

    [Description("Hvornår linjen blev skrevet (UTC).")]
    public DateTime TimestampUtc { get; set; }

    [Description("Linjens level: Verbose, Debug, Information, Warning, Error eller Fatal.")]
    public string Level { get; set; } = string.Empty;

    [Description("Beskeden med værdierne indsat.")]
    public string Message { get; set; } = string.Empty;

    [Description("Exception med stack trace, hvis linjen har en. Ellers null.")]
    public string? Exception { get; set; }

    [Description("Linjens properties som JSON (fx SourceContext og RequestPath). Kan være null.")]
    public string? Properties { get; set; }
}
