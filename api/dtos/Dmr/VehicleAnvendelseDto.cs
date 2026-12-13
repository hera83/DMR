using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Én anvendelse i køretøjets liste over anvendelser.")]
public class VehicleAnvendelseDto
{
    [Description("Kode for anvendelsen.")]
    public long? AnvendelseNummer { get; set; }

    [Description("Anvendelsen, fx Privat personkørsel.")]
    public string? AnvendelseNavn { get; set; }
}
