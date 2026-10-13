namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>A row from the <c>KoeretoejBlokeringAarsag</c> table: a reason the vehicle is blocked.</summary>
public class KoeretoejBlokeringAarsagDto
{
    public long? TypeNummer { get; set; }
    public string? TypeNavn { get; set; }
}
