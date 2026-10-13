namespace api.Dtos.Dmr;

/// <summary>One usage in the vehicle's full usage list (only multi-usage vehicles have one).</summary>
public class VehicleAnvendelseDto
{
    public long? AnvendelseNummer { get; set; }
    public string? AnvendelseNavn { get; set; }
}
