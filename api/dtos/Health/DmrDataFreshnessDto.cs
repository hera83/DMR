using System.ComponentModel;

namespace api.Dtos.Health;

[Description("Hvor gammelt det nyeste DMR-datasæt er, målt på kildefilens ændringsdato på Motorstyrelsens FTP.")]
public class DmrDataFreshnessDto
{
    [Description("Datasættets status: Healthy, Warning eller Unhealthy.")]
    public string Status { get; set; } = string.Empty;

    [Description("Forklaring, når status ikke er Healthy. Ellers null.")]
    public string? Message { get; set; }

    [Description("Navnet på eksportfilen fra FTP, som datasættet er bygget af.")]
    public string? SourceFileName { get; set; }

    [Description("Eksportfilens ændringsdato på FTP (UTC). Alderen måles herfra.")]
    public DateTime? SourceFileModifiedAt { get; set; }

    [Description("Hvornår datasættet blev bygget på serveren (UTC).")]
    public DateTime? DatasetCreatedAt { get; set; }

    [Description("Datasættets alder i dage, målt fra sourceFileModifiedAt.")]
    public double? AgeInDays { get; set; }

    [Description("true, mens den allerførste indlæsning kører, og der endnu ikke er et datasæt.")]
    public bool IngestInProgress { get; set; }
}
