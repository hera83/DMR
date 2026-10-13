namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>A row from the <c>KoeretoejAnvendelse</c> table: a vehicle's full usage list (only multi-usage vehicles have one).</summary>
public class KoeretoejAnvendelseDto
{
    public long? AnvendelseNummer { get; set; }
    public string? AnvendelseNavn { get; set; }
}
