namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>A row from the <c>KoeretoejDrivmiddel</c> table: a fuel/power source (two rows for a hybrid).</summary>
public class KoeretoejDrivmiddelDto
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
