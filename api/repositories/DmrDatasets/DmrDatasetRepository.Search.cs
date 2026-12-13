using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Mappers;
using Microsoft.Data.Sqlite;

namespace api.Repositories.DmrDatasets;

/// <summary>Vehicle search with filters and paging in the newest dataset file. Fast enough to await inside an HTTP
/// request, because every search starts from an index (see Documents/DmrDatasets.md, Indekser).</summary>
public partial class DmrDatasetRepository
{
    public const int MaxSearchPageSize = 100;

    /// <summary>
    /// Order of a search on make: exactly the search index's columns plus rowid, so SQLite walks the index in order,
    /// never sorts, and the rows a page skips are never read from the table.
    /// </summary>
    private const string SearchIndexOrderBy =
        "MaerkeNavn COLLATE NOCASE, ModelNavn COLLATE NOCASE, Status, KoeretoejArtNavn, ModelAar, rowid";

    public async Task<KoeretoejSearchResultDto?> SearchVehiclesAsync(SearchKoeretoejerDto search, CancellationToken cancellationToken = default)
    {
        var registreringNummer = Clean(search.RegistreringNummer);
        var stelNummer = Clean(search.StelNummer);
        var maerkeNavn = Clean(search.MaerkeNavn);
        if (registreringNummer is null && stelNummer is null && maerkeNavn is null)
        {
            // The API and MCP validate this first (400). Without one of the three, SQLite would read all 13 million rows.
            throw new ArgumentException("Set RegistreringNummer, StelNummer or MaerkeNavn: they are the only indexed filters.", nameof(search));
        }

        var dataset = await GetLatestAsync(cancellationToken);
        if (dataset is null)
        {
            return null;
        }

        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, MaxSearchPageSize);
        var result = new KoeretoejSearchResultDto { Dataset = dataset, Page = page, PageSize = pageSize };

        List<string> where = [];
        List<(string Name, object Value)> parameters = [];
        if (registreringNummer is not null)
        {
            // IX_Koeretoej_RegistreringNummer (the column is NOCASE).
            where.Add("RegistreringNummer = @RegistreringNummer COLLATE NOCASE");
            parameters.Add(("@RegistreringNummer", registreringNummer));
        }
        if (stelNummer is not null)
        {
            // IX_Koeretoej_StelNummer is case-sensitive. VINs are upper case (one in 13 million isn't), so look up both
            // the value as given and in upper case: two seeks in the index instead of a scan.
            where.Add("StelNummer IN (@StelNummer, @StelNummerUpper)");
            parameters.Add(("@StelNummer", stelNummer));
            parameters.Add(("@StelNummerUpper", stelNummer.ToUpperInvariant()));
        }
        if (maerkeNavn is not null)
        {
            // A prefix LIKE on a column the search index has as NOCASE: SQLite turns it into a range seek in the index
            // (the LIKE optimization; it re-prepares the statement once the parameter is bound). Like NOCASE, LIKE only
            // ignores case for ASCII letters.
            where.Add(@"MaerkeNavn LIKE @MaerkeNavn ESCAPE '\'");
            parameters.Add(("@MaerkeNavn", EscapeLike(maerkeNavn) + "%"));
        }

        // The rest only narrow down. Every one of these columns is in the search index, so with a make they are checked
        // on index entries; with a number or VIN there are only a handful of rows to check.
        if (Clean(search.ModelNavn) is { } modelNavn)
        {
            where.Add(@"ModelNavn LIKE @ModelNavn ESCAPE '\'");
            parameters.Add(("@ModelNavn", "%" + EscapeLike(modelNavn) + "%"));
        }
        if (Clean(search.Status) is { } status)
        {
            where.Add("Status = @Status COLLATE NOCASE");
            parameters.Add(("@Status", status));
        }
        if (Clean(search.KoeretoejArtNavn) is { } koeretoejArtNavn)
        {
            where.Add("KoeretoejArtNavn = @KoeretoejArtNavn COLLATE NOCASE");
            parameters.Add(("@KoeretoejArtNavn", koeretoejArtNavn));
        }
        if (search.ModelAarFra is { } modelAarFra)
        {
            where.Add("ModelAar >= @ModelAarFra");
            parameters.Add(("@ModelAarFra", modelAarFra));
        }
        if (search.ModelAarTil is { } modelAarTil)
        {
            where.Add("ModelAar <= @ModelAarTil");
            parameters.Add(("@ModelAarTil", modelAarTil));
        }

        var whereSql = " WHERE " + string.Join(" AND ", where);

        // A number or VIN finds a handful of rows: show the active vehicle first, as GetVehicle picks it. A make can
        // find a million: follow the index.
        var byNumberOrVin = registreringNummer is not null || stelNummer is not null;
        var orderBy = byNumberOrVin ? ActiveFirstOrderBy + ", KoeretoejIdent" : SearchIndexOrderBy;

        await using var connection = await OpenDatasetForReadAsync(dataset, cancellationToken);

        await using (var count = connection.CreateCommand())
        {
            count.CommandText = "SELECT COUNT(*) FROM Koeretoej" + whereSql + ";";
            AddParameters(count, parameters);
            result.TotalCount = Convert.ToInt32(await count.ExecuteScalarAsync(cancellationToken));
        }

        if (result.TotalCount <= (long)(page - 1) * pageSize)
        {
            return result;
        }

        await using var query = connection.CreateCommand();
        query.CommandText =
            $"SELECT {KoeretoejMapper.ListItemColumns} FROM Koeretoej{whereSql} ORDER BY {orderBy} LIMIT @Take OFFSET @Skip;";
        AddParameters(query, parameters);
        if (byNumberOrVin)
        {
            query.Parameters.AddWithValue("@Today", TodayDanish());
        }
        query.Parameters.AddWithValue("@Take", pageSize);
        query.Parameters.AddWithValue("@Skip", (long)(page - 1) * pageSize);

        await using var reader = await query.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Items.Add(reader.ToKoeretoejListItemDto());
        }

        return result;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

    private static void AddParameters(SqliteCommand command, List<(string Name, object Value)> parameters)
    {
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }
    }
}
