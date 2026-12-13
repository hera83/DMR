using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Mappers;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>The brand summary of the newest dataset file (<see cref="DmrDatasetSchema.MaerkeOversigtTable"/>).</summary>
public partial class DmrDatasetRepository
{
    public const int MaxMaerkePageSize = 500;

    public async Task<MaerkeSearchResultDto?> GetMaerkerAsync(SearchMaerkerDto search, CancellationToken cancellationToken = default)
    {
        var dataset = await GetLatestAsync(cancellationToken);
        if (dataset is null)
        {
            return null;
        }

        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, MaxMaerkePageSize);
        var result = new MaerkeSearchResultDto { Dataset = dataset, Page = page, PageSize = pageSize };

        await using var connection = await OpenDatasetForReadAsync(dataset, cancellationToken);

        // The import builds the table, and EnsureIndexesAsync adds it to older files at startup. Until then, compute
        // it on the fly: correct, but ~10 s (and a full scan if the search index isn't there either).
        var source = await SchemaObjectExistsAsync(connection, "table", MaerkeOversigtTable, cancellationToken)
            ? MaerkeOversigtTable
            : $"({SelectMaerkeOversigtSql})";

        // At most ~6,000 small rows, so read every match and page in memory: one pass over the source, also when it
        // is computed on the fly.
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {MaerkeMapper.Columns} FROM {source}";
        if (Clean(search.MaerkeNavn) is { } maerkeNavn)
        {
            command.CommandText += @" WHERE MaerkeNavn LIKE @MaerkeNavn ESCAPE '\'";
            command.Parameters.AddWithValue("@MaerkeNavn", EscapeLike(maerkeNavn) + "%");
        }
        command.CommandText += " ORDER BY RegisteredCount DESC, VehicleCount DESC, MaerkeNavn COLLATE NOCASE;";

        List<MaerkeDto> matches = [];
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                matches.Add(reader.ToMaerkeDto());
            }
        }

        result.TotalCount = matches.Count;
        var skip = (long)(page - 1) * pageSize;
        result.Items = skip >= matches.Count ? [] : matches.Skip((int)skip).Take(pageSize).ToList();
        return result;
    }
}
