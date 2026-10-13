namespace api.Dtos.Dmr;

/// <summary>A piece of equipment on the vehicle.</summary>
public class VehicleUdstyrDto
{
    public long? UdstyrTypeNummer { get; set; }
    public string? UdstyrTypeNavn { get; set; }
    public long? Antal { get; set; }
    public long? VisesVedSyn { get; set; }
    public long? VisesVedForespoergsel { get; set; }
    public long? VisesVedStandardOprettelse { get; set; }
}
