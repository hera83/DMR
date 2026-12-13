namespace api.Repositories.DmrDatasets.Dtos;

/// <summary>Filter and paging for <c>GetMaerkerAsync</c>.</summary>
public class SearchMaerkerDto
{
    /// <summary>Prefix, case-insensitive (ASCII letters), like the make filter in <c>SearchVehiclesAsync</c>. Null: all makes.</summary>
    public string? MaerkeNavn { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 100;
}
