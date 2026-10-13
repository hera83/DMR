using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Mappers;
using Microsoft.Data.Sqlite;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>Vehicle lookups in the newest dataset file. Fast enough to await inside an HTTP request.</summary>
public partial class DmrDatasetRepository
{
    public async Task<VehicleLookupDto?> GetVehicleByRegistreringNummerAsync(string registreringNummer, CancellationToken cancellationToken = default)
    {
        registreringNummer = registreringNummer.Trim();
        if (registreringNummer.Length == 0)
        {
            return null;
        }

        var dataset = await GetLatestAsync(cancellationToken);
        if (dataset is null)
        {
            return null;
        }

        var databasePath = GetDatabasePath(dataset.DatabaseFileName);
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException($"The current DMR dataset's database file '{dataset.DatabaseFileName}' is missing.");
        }

        // ReadOnly: a lookup never writes. Pooling=False: a pooled handle would keep the file locked past
        // Dispose(), which would make PruneAsync fail to delete this file once it falls out of retention.
        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        await connection.OpenAsync(cancellationToken);

        var koeretoej = await ReadKoeretoejAsync(connection, registreringNummer, cancellationToken);
        if (koeretoej is null)
        {
            return null;
        }

        var ident = koeretoej.KoeretoejIdent;
        koeretoej.Anvendelser = await ReadChildRowsAsync(connection, "KoeretoejAnvendelse", AnvendelseColumns, ident, KoeretoejMapper.ToKoeretoejAnvendelseDto, cancellationToken);
        koeretoej.SupplerendeKarrosserier = await ReadChildRowsAsync(connection, "KoeretoejSupplerendeKarrosseri", SupplerendeKarrosseriColumns, ident, KoeretoejMapper.ToKoeretoejSupplerendeKarrosseriDto, cancellationToken);
        koeretoej.Drivmidler = await ReadChildRowsAsync(connection, "KoeretoejDrivmiddel", DrivmiddelColumns, ident, KoeretoejMapper.ToKoeretoejDrivmiddelDto, cancellationToken);
        koeretoej.Udstyr = await ReadChildRowsAsync(connection, "KoeretoejUdstyr", UdstyrColumns, ident, KoeretoejMapper.ToKoeretoejUdstyrDto, cancellationToken);
        koeretoej.BlokeringAarsager = await ReadChildRowsAsync(connection, "KoeretoejBlokeringAarsag", BlokeringAarsagColumns, ident, KoeretoejMapper.ToKoeretoejBlokeringAarsagDto, cancellationToken);
        koeretoej.Tilladelser = await ReadChildRowsAsync(connection, "KoeretoejTilladelse", TilladelseColumns, ident, KoeretoejMapper.ToKoeretoejTilladelseDto, cancellationToken);

        return new VehicleLookupDto { Dataset = dataset, Koeretoej = koeretoej };
    }

    private static async Task<KoeretoejDto?> ReadKoeretoejAsync(SqliteConnection connection, string registreringNummer, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        // The column is already COLLATE NOCASE (see DmrDatasetSchema.KoeretoejColumns), which is what lets
        // the index be used. The query-side COLLATE NOCASE costs nothing on such a file, and keeps lookups
        // case-insensitive against a file built before the column got its collation.
        command.CommandText =
            $"SELECT {string.Join(", ", KoeretoejColumns.Select(c => c.Name))} FROM Koeretoej " +
            "WHERE RegistreringNummer = @RegistreringNummer COLLATE NOCASE LIMIT 1;";
        command.Parameters.AddWithValue("@RegistreringNummer", registreringNummer);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? reader.ToKoeretoejDto() : null;
    }

    private static async Task<List<T>> ReadChildRowsAsync<T>(
        SqliteConnection connection,
        string table,
        (string Name, string SqlType)[] columns,
        string koeretoejIdent,
        Func<SqliteDataReader, T> map,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {string.Join(", ", columns.Select(c => c.Name))} FROM {table} WHERE KoeretoejIdent = @KoeretoejIdent;";
        command.Parameters.AddWithValue("@KoeretoejIdent", koeretoejIdent);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var results = new List<T>();
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(map(reader));
        }
        return results;
    }
}
