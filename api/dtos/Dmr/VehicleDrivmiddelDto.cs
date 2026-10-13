namespace api.Dtos.Dmr;

/// <summary>A fuel/power source (two rows for a hybrid).</summary>
public class VehicleDrivmiddelDto
{
    public long? DrivkraftTypeNummer { get; set; }
    public string? DrivkraftTypeNavn { get; set; }
    public double? KmPerLiter { get; set; }
    public double? CO2Udslip { get; set; }
    public double? ElektriskForbrug { get; set; }
    public long? MaaleNormNummer { get; set; }
    public string? MaaleNormNavn { get; set; }
    public long? ErPrimaer { get; set; }
}
