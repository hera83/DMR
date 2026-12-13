using System.Globalization;
using api.Repositories.DmrDatasets.Dtos;
using api.Repositories.DmrDatasets.Mappers;
using Microsoft.Data.Sqlite;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>Vehicle lookups in the newest dataset file. Fast enough to await inside an HTTP request.</summary>
public partial class DmrDatasetRepository
{
    public Task<VehicleLookupDto?> GetVehicleByRegistreringNummerAsync(string registreringNummer, CancellationToken cancellationToken = default)
    {
        registreringNummer = registreringNummer.Trim();
        return registreringNummer.Length == 0
            ? Task.FromResult<VehicleLookupDto?>(null)
            : LookupVehicleAsync((connection, token) => ReadKoeretoejByRegistreringNummerAsync(connection, registreringNummer, token), cancellationToken);
    }

    public Task<VehicleLookupDto?> GetVehicleByKoeretoejIdentAsync(string koeretoejIdent, CancellationToken cancellationToken = default)
    {
        koeretoejIdent = koeretoejIdent.Trim();
        return koeretoejIdent.Length == 0
            ? Task.FromResult<VehicleLookupDto?>(null)
            : LookupVehicleAsync((connection, token) => ReadKoeretoejByIdentAsync(connection, koeretoejIdent, token), cancellationToken);
    }

    /// <summary>
    /// One full vehicle from the newest dataset: <paramref name="readKoeretoej"/> finds the Koeretoej row, and this
    /// adds the six child lists. Null if no dataset is imported yet, or if the row isn't found.
    /// </summary>
    private async Task<VehicleLookupDto?> LookupVehicleAsync(
        Func<SqliteConnection, CancellationToken, Task<KoeretoejDto?>> readKoeretoej,
        CancellationToken cancellationToken)
    {
        var dataset = await GetLatestAsync(cancellationToken);
        if (dataset is null)
        {
            return null;
        }

        await using var connection = await OpenDatasetForReadAsync(dataset, cancellationToken);
        var koeretoej = await readKoeretoej(connection, cancellationToken);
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

    /// <summary>Opens a dataset file for lookups. The caller disposes the connection.</summary>
    private async Task<SqliteConnection> OpenDatasetForReadAsync(DmrDatasetDto dataset, CancellationToken cancellationToken)
    {
        var databasePath = GetDatabasePath(dataset.DatabaseFileName);
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException($"The current DMR dataset's database file '{dataset.DatabaseFileName}' is missing.");
        }

        // ReadOnly: a lookup never writes. Pooling=False: a pooled handle would keep the file locked past
        // Dispose(), which would make PruneAsync fail to delete this file once it falls out of retention.
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task<KoeretoejDto?> ReadKoeretoejByIdentAsync(SqliteConnection connection, string koeretoejIdent, CancellationToken cancellationToken)
    {
        // KoeretoejIdent is the primary key, so this is one lookup in its automatic index.
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"SELECT {string.Join(", ", KoeretoejColumns.Select(c => c.Name))} FROM Koeretoej WHERE KoeretoejIdent = @KoeretoejIdent;";
        command.Parameters.AddWithValue("@KoeretoejIdent", koeretoejIdent);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? reader.ToKoeretoejDto() : null;
    }

    private static async Task<KoeretoejDto?> ReadKoeretoejByRegistreringNummerAsync(SqliteConnection connection, string registreringNummer, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        // The column is already COLLATE NOCASE (see DmrDatasetSchema.KoeretoejColumns), which is what lets
        // the index be used. The query-side COLLATE NOCASE costs nothing on such a file, and keeps lookups
        // case-insensitive against a file built before the column got its collation.
        //
        // A registration number isn't unique: the export also has the vehicles that carried it before (deregistered,
        // scrapped or exported, with RegistreringNummerUdloebDato set to when the number left them). Measured on
        // dmr_2026-10-11.db: 139,401 numbers sit on 2-4 vehicles. The active vehicle comes first: status Registreret and
        // the number not expired (no expiry date, or one that is today or later, as on a personalised plate). If no
        // vehicle is active, the newest status change wins, i.e. the vehicle that had the number last. Each number has
        // at most a handful of rows, so the sort after the index lookup costs nothing.
        command.CommandText =
            $"SELECT {string.Join(", ", KoeretoejColumns.Select(c => c.Name))} FROM Koeretoej " +
            $"WHERE RegistreringNummer = @RegistreringNummer COLLATE NOCASE ORDER BY {ActiveFirstOrderBy} LIMIT 1;";
        command.Parameters.AddWithValue("@RegistreringNummer", registreringNummer);
        command.Parameters.AddWithValue("@Today", TodayDanish());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? reader.ToKoeretoejDto() : null;
    }

    /// <summary>
    /// ORDER BY that puts the active vehicle first: status Registreret and the registration number not expired (no
    /// expiry date, or one that is today or later, as on a personalised plate). Then the newest status change, i.e. the
    /// vehicle that had the number last. Needs the parameter @Today (<see cref="TodayDanish"/>).
    /// </summary>
    private const string ActiveFirstOrderBy =
        "CASE WHEN Status = 'Registreret' AND (RegistreringNummerUdloebDato IS NULL " +
        "OR substr(RegistreringNummerUdloebDato, 1, 10) >= @Today) THEN 0 ELSE 1 END, StatusDato DESC";

    /// <summary>Today as yyyy-MM-dd in Danish time. The export's dates are Danish calendar dates (e.g.
    /// 2027-09-14+02:00), and DateTime.Now is Danish time: the container runs with TZ=Europe/Copenhagen (docker.md).</summary>
    private static string TodayDanish() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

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
