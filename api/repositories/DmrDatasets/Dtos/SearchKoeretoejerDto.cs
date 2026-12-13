namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>
/// Filters for <c>SearchVehiclesAsync</c>, combined with AND. At least one of <see cref="RegistreringNummer"/>,
/// <see cref="StelNummer"/> and <see cref="MaerkeNavn"/> must be set: they are the ones with an index, and the rest
/// only narrow down what those find (anything else would read all 13 million rows).
/// </summary>
public class SearchKoeretoejerDto
{
    /// <summary>Exact, case-insensitive. All vehicles that have carried the number.</summary>
    public string? RegistreringNummer { get; set; }

    /// <summary>Exact, as given or in upper case.</summary>
    public string? StelNummer { get; set; }

    /// <summary>Prefix, case-insensitive (ASCII letters).</summary>
    public string? MaerkeNavn { get; set; }

    /// <summary>Contains, case-insensitive (ASCII letters).</summary>
    public string? ModelNavn { get; set; }

    /// <summary>Exact, case-insensitive (ASCII letters).</summary>
    public string? Status { get; set; }

    /// <summary>Exact, case-insensitive (ASCII letters).</summary>
    public string? KoeretoejArtNavn { get; set; }

    public int? ModelAarFra { get; set; }
    public int? ModelAarTil { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
