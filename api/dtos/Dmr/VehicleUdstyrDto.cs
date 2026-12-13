using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Et stykke udstyr på køretøjet.")]
public class VehicleUdstyrDto
{
    [Description("Kode for udstyret.")]
    public long? UdstyrTypeNummer { get; set; }

    [Description("Udstyret, fx Anhængertræk.")]
    public string? UdstyrTypeNavn { get; set; }

    [Description("Antal af udstyret.")]
    public long? Antal { get; set; }

    [Description("Om udstyret vises ved syn. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? VisesVedSyn { get; set; }

    [Description("Om udstyret vises ved forespørgsel. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? VisesVedForespoergsel { get; set; }

    [Description("Om udstyret vises ved standardoprettelse. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? VisesVedStandardOprettelse { get; set; }
}
