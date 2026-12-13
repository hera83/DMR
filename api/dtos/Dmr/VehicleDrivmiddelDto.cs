using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Et drivmiddel med forbrug og udledning. En hybrid har to.")]
public class VehicleDrivmiddelDto
{
    [Description("Kode for drivmidlet.")]
    public long? DrivkraftTypeNummer { get; set; }

    [Description("Drivmidlet, fx Benzin, Diesel eller El.")]
    public string? DrivkraftTypeNavn { get; set; }

    [Description("Brændstofforbrug i km pr. liter.")]
    public double? KmPerLiter { get; set; }

    [Description("CO2-udledning i g/km.")]
    public double? CO2Udslip { get; set; }

    [Description("Elforbrug i Wh/km.")]
    public double? ElektriskForbrug { get; set; }

    [Description("Kode for den norm, forbruget er målt efter.")]
    public long? MaaleNormNummer { get; set; }

    [Description("Normen, forbruget er målt efter, fx WLTP eller NEDC.")]
    public string? MaaleNormNavn { get; set; }

    [Description("Om det er køretøjets primære drivmiddel. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? ErPrimaer { get; set; }
}
