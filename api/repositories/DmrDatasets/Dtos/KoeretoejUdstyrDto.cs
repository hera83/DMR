namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>A row from the <c>KoeretoejUdstyr</c> table: a piece of equipment.</summary>
public class KoeretoejUdstyrDto
{
    public long? UdstyrTypeNummer { get; set; }
    public string? UdstyrTypeNavn { get; set; }
    public long? Antal { get; set; }
    public long? VisesVedSyn { get; set; }
    public long? VisesVedForespoergsel { get; set; }
    public long? VisesVedStandardOprettelse { get; set; }
}
