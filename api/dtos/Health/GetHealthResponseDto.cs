using System.ComponentModel;

namespace api.Dtos.Health;

[Description("Serverens status og hvor friske DMR-dataene er.")]
public class GetHealthResponseDto
{
    [Description("Samlet status: Healthy, Warning eller Unhealthy. API'et svarer 503 ved Unhealthy og ellers 200.")]
    public string Status { get; set; } = string.Empty;

    [Description("Serverens tid, da svaret blev lavet (UTC).")]
    public DateTime TimestampUtc { get; set; }

    [Description("Hvor lang tid health-tjekket tog i millisekunder.")]
    public double ResponseTimeMs { get; set; }

    [Description("Hvor mange sekunder serveren har kørt siden sidste start.")]
    public double UptimeSeconds { get; set; }

    [Description("Miljøet, serveren kører i, fx Production eller Development.")]
    public string Environment { get; set; } = string.Empty;

    [Description("Serverens version, hvis den kendes.")]
    public string? Version { get; set; }

    [Description("Hvor gammelt det nyeste DMR-datasæt er. null, hvis tjekket fejlede (se errorMessage).")]
    public DmrDataFreshnessDto? DmrDataFreshness { get; set; }

    [Description("Fejlbesked, hvis selve health-tjekket fejlede (fx hvis databasen ikke kunne læses). Ellers null.")]
    public string? ErrorMessage { get; set; }
}
