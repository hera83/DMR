using System.Globalization;
using api.Repositories.DmrDatasets.Dtos.Xml;
using Microsoft.Data.Sqlite;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// Writes vehicles into a dataset file under construction. Only ever used from the single writer thread in
/// <c>DmrDatasetRepository.ImportToSqlite</c>. What keeps ~14 million vehicles at minutes instead of hours (see
/// Documents/DmrDatasets.md "Ydelse"):
/// <list type="bullet">
/// <item>One <see cref="PreparedInsert"/> per table, values bound by position, many vehicles per transaction.</item>
/// <item>Koeretoej's primary key is the only index maintained during the load (the import's page cache keeps it in
/// memory); every other index is built afterwards by <see cref="DmrDatasetSchema.CreateIndexes"/>.</item>
/// <item>Duplicates never touch the child tables during the load (see <see cref="Add"/> and <see cref="Finish"/>).</item>
/// </list>
/// </summary>
internal sealed class VehicleBatchWriter : IDisposable
{
    private const string ParentRowIdParameter = "@" + ParentRowIdColumn;

    private readonly SqliteConnection _connection;
    private readonly int _batchSize;
    private readonly SqliteCommand _findKoeretoej;
    private readonly SqliteCommand _deleteKoeretoej;
    private readonly PreparedInsert _insertKoeretoej;
    private readonly PreparedInsert _insertAnvendelse;
    private readonly PreparedInsert _insertSupplerendeKarrosseri;
    private readonly PreparedInsert _insertDrivmiddel;
    private readonly PreparedInsert _insertUdstyr;
    private readonly PreparedInsert _insertBlokeringAarsag;
    private readonly PreparedInsert _insertTilladelse;

    /// <summary>Rowids of Koeretoej rows replaced by a later duplicate; their child rows are deleted in <see cref="Finish"/>.</summary>
    private readonly List<long> _replacedRowIds = [];

    private SqliteTransaction? _transaction;
    private int _pending;
    private long _lastRowId;

    /// <summary>Distinct vehicles written (one Koeretoej row each).</summary>
    public int Vehicles { get; private set; }

    /// <summary>Records for a KoeretoejIdent that was already written, whether they replaced it or were dropped.</summary>
    public int DuplicateRecords { get; private set; }

    public VehicleBatchWriter(SqliteConnection connection, int batchSize)
    {
        _connection = connection;
        _batchSize = batchSize;

        _findKoeretoej = connection.CreateCommand();
        _findKoeretoej.CommandText = "SELECT rowid, LeasingGyldigFra FROM Koeretoej WHERE KoeretoejIdent = @KoeretoejIdent;";
        _findKoeretoej.Parameters.Add(new SqliteParameter("@KoeretoejIdent", DBNull.Value));
        _deleteKoeretoej = connection.CreateCommand();
        _deleteKoeretoej.CommandText = "DELETE FROM Koeretoej WHERE rowid = @RowId;";
        _deleteKoeretoej.Parameters.Add(new SqliteParameter("@RowId", DBNull.Value));

        // The rowid is set explicitly and only ever grows. SQLite would otherwise hand a just-deleted highest rowid to
        // the next row, so a duplicate right after the record it replaces would inherit that record's rowid and lose
        // its own child rows in Finish.
        _insertKoeretoej = new PreparedInsert(connection, BuildInsertSql("Koeretoej", [("rowid", ""), .. KoeretoejColumns]));
        _insertAnvendelse = ChildInsert("KoeretoejAnvendelse", AnvendelseColumns);
        _insertSupplerendeKarrosseri = ChildInsert("KoeretoejSupplerendeKarrosseri", SupplerendeKarrosseriColumns);
        _insertDrivmiddel = ChildInsert("KoeretoejDrivmiddel", DrivmiddelColumns);
        _insertUdstyr = ChildInsert("KoeretoejUdstyr", UdstyrColumns);
        _insertBlokeringAarsag = ChildInsert("KoeretoejBlokeringAarsag", BlokeringAarsagColumns);
        _insertTilladelse = ChildInsert("KoeretoejTilladelse", TilladelseColumns);

        BeginBatch();

        PreparedInsert ChildInsert(string table, (string Name, string SqlType)[] columns) =>
            new(connection, BuildInsertSql(table, WithParentRowId(columns)));
    }

    /// <summary>
    /// Writes one vehicle. KoeretoejIdent is not unique in the export: a leased vehicle has one record per leasing
    /// period, in no particular order. Of several records for the same vehicle, the one with the latest
    /// <c>LeasingGyldigFra</c> is kept (a missing date counts as oldest; on equal dates the later record wins). The
    /// losing Koeretoej row is deleted right away through the in-memory primary key; its child rows are left for
    /// <see cref="Finish"/>, which removes them all in one pass instead of an indexed DELETE per child table here.
    /// </summary>
    public void Add(StatistikXml vehicle)
    {
        if (FindKoeretoej(vehicle.KoeretoejIdent!) is { } earlier)
        {
            DuplicateRecords++;
            if (!StartsSameOrLater(vehicle.LeasingGyldigFra, earlier.LeasingGyldigFra))
                return;

            _deleteKoeretoej.Parameters[0].Value = earlier.RowId;
            _deleteKoeretoej.ExecuteNonQuery();
            _replacedRowIds.Add(earlier.RowId);
        }
        else
        {
            Vehicles++;
        }

        var rowId = ++_lastRowId;
        WriteKoeretoej(vehicle, rowId);
        WriteAnvendelseList(vehicle, rowId);
        WriteSupplerendeKarrosseriList(vehicle, rowId);
        WriteDrivmiddelList(vehicle, rowId);
        WriteUdstyrList(vehicle, rowId);
        WriteBlokeringAarsagList(vehicle, rowId);
        WriteTilladelseList(vehicle, rowId);

        if (++_pending >= _batchSize)
        {
            CommitBatch();
            BeginBatch();
        }
    }

    /// <summary>Commits the last batch and deletes the child rows of every replaced duplicate. Call once, after the last <see cref="Add"/>.</summary>
    public void Finish()
    {
        // Unconditionally: when the last vehicle completed a batch, an empty transaction is still open.
        CommitBatch();
        if (_replacedRowIds.Count == 0)
            return;

        using var transaction = _connection.BeginTransaction();
        Execute("CREATE TEMP TABLE ReplacedKoeretoej (RowId INTEGER PRIMARY KEY);", transaction);
        using (var insert = _connection.CreateCommand())
        {
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO temp.ReplacedKoeretoej (RowId) VALUES (@RowId);";
            var rowId = insert.Parameters.Add(new SqliteParameter("@RowId", DBNull.Value));
            foreach (var replacedRowId in _replacedRowIds)
            {
                rowId.Value = replacedRowId;
                insert.ExecuteNonQuery();
            }
        }

        foreach (var (table, _) in ChildTables)
            Execute($"DELETE FROM {table} WHERE {ParentRowIdColumn} IN (SELECT RowId FROM temp.ReplacedKoeretoej);", transaction);
        Execute("DROP TABLE temp.ReplacedKoeretoej;", transaction);
        transaction.Commit();
    }

    private (long RowId, string? LeasingGyldigFra)? FindKoeretoej(string koeretoejIdent)
    {
        _findKoeretoej.Parameters[0].Value = koeretoejIdent;
        using var reader = _findKoeretoej.ExecuteReader();
        return reader.Read() ? (reader.GetInt64(0), reader.IsDBNull(1) ? null : reader.GetString(1)) : null;
    }

    private static bool StartsSameOrLater(string? candidate, string? current) =>
        Nullable.Compare(ParseDate(candidate), ParseDate(current)) >= 0;

    /// <summary>The export writes dates as xs:date with an offset ("2026-10-03+02:00"). Null if missing or unreadable.</summary>
    private static DateOnly? ParseDate(string? value) =>
        value is { Length: >= 10 } &&
        DateOnly.TryParseExact(value.AsSpan(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private void Execute(string sql, SqliteTransaction transaction)
    {
        using var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private void BeginBatch()
    {
        _transaction = _connection.BeginTransaction();
        _findKoeretoej.Transaction = _transaction;
        _deleteKoeretoej.Transaction = _transaction;
    }

    private void CommitBatch()
    {
        _transaction!.Commit();
        _transaction.Dispose();
        _transaction = null;
        _pending = 0;
    }

    private void WriteKoeretoej(StatistikXml v, long rowId)
    {
        var grund = v.KoeretoejOplysningGrundStruktur;
        var betegnelse = grund?.KoeretoejBetegnelseStruktur;
        var farve = grund?.KoeretoejFarveStruktur?.FarveTypeStruktur;
        var karrosseri = grund?.KarrosseriTypeStruktur;
        var norm = grund?.KoeretoejNormStruktur?.NormTypeStruktur;
        var miljoe = grund?.KoeretoejMiljoeOplysningStruktur;
        var motor = grund?.KoeretoejMotorStruktur;
        var syn = v.SynResultatStruktur;
        // Multi-usage vehicles carry the full list under KoeretoejAnvendelseSamlingStruktur (written to
        // the KoeretoejAnvendelse child table below); this single Struktur is always present too and
        // holds the vehicle's primary usage, which is what lands on the flat main-table columns.
        var anvendelse = v.KoeretoejAnvendelseStruktur;

        var cmd = _insertKoeretoej;
        cmd.Set("@rowid", rowId);
        cmd.Set("@KoeretoejIdent", v.KoeretoejIdent);
        cmd.Set("@KoeretoejArtNummer", v.KoeretoejArtNummer);
        cmd.Set("@KoeretoejArtNavn", v.KoeretoejArtNavn);
        cmd.Set("@AnvendelseNummer", anvendelse?.Nummer);
        cmd.Set("@AnvendelseNavn", anvendelse?.Navn);
        cmd.Set("@LeasingGyldigFra", v.LeasingGyldigFra);
        cmd.Set("@LeasingGyldigTil", v.LeasingGyldigTil);
        cmd.Set("@RegistreringNummer", v.RegistreringNummerNummer);
        cmd.Set("@RegistreringNummerRettighedGyldigFra", v.RegistreringNummerRettighedGyldigFra);
        cmd.Set("@RegistreringNummerRettighedGyldigTil", v.RegistreringNummerRettighedGyldigTil);
        cmd.Set("@RegistreringNummerUdloebDato", v.RegistreringNummerUdloebDato);
        cmd.Set("@OprettetUdFra", grund?.OprettetUdFra);
        cmd.Set("@Status", grund?.Status);
        cmd.Set("@StatusDato", grund?.StatusDato);
        cmd.Set("@FoersteRegistreringDato", grund?.FoersteRegistreringDato);
        cmd.Set("@StelNummer", grund?.StelNummer);
        cmd.Set("@StelNummerAnbringelse", grund?.StelNummerAnbringelse);
        cmd.Set("@TotalVaegt", grund?.TotalVaegt);
        cmd.Set("@EgenVaegt", grund?.EgenVaegt);
        cmd.Set("@TekniskTotalVaegt", grund?.TekniskTotalVaegt);
        cmd.Set("@AkselAntal", grund?.AkselAntal);
        cmd.Set("@AkselAfstand", grund?.AkselAfstand);
        cmd.Set("@StoersteAkselTryk", grund?.StoersteAkselTryk);
        cmd.Set("@TilkoblingMulighed", grund?.TilkoblingMulighed);
        cmd.Set("@TilkoblingsvaegtUdenBremser", grund?.TilkoblingsvaegtUdenBremser);
        cmd.Set("@TilkoblingsvaegtMedBremser", grund?.TilkoblingsvaegtMedBremser);
        cmd.Set("@TypeAnmeldelseNummer", grund?.TypeAnmeldelseNummer);
        cmd.Set("@TypeGodkendelseNummer", grund?.TypeGodkendelseNummer);
        cmd.Set("@TypegodkendtKategori", grund?.TypegodkendtKategori);
        cmd.Set("@EUVariant", grund?.EUVariant);
        cmd.Set("@EUVersion", grund?.EUVersion);
        cmd.Set("@Kommentar", grund?.Kommentar);
        cmd.Set("@AntalDoere", grund?.AntalDoere);
        cmd.Set("@AntalGear", grund?.AntalGear);
        cmd.Set("@Trafikskade", grund?.Trafikskade);
        cmd.Set("@NCAPTest", grund?.NCAPTest);
        cmd.Set("@Koeretoejstand", grund?.Koeretoejstand);
        cmd.Set("@TraekkendeAksler", grund?.TraekkendeAksler);
        cmd.Set("@EgnetTilTaxi", grund?.EgnetTilTaxi);
        cmd.Set("@KoereklarVaegtMaksimum", grund?.KoereklarVaegtMaksimum);
        cmd.Set("@KoereklarVaegtMinimum", grund?.KoereklarVaegtMinimum);
        cmd.Set("@MaksimumHastighed", grund?.MaksimumHastighed);
        cmd.Set("@ModelAar", grund?.ModelAar);
        cmd.Set("@OevrigtUdstyr", grund?.OevrigtUdstyr);
        cmd.Set("@PaahaengVognTotalVaegt", grund?.PaahaengVognTotalVaegt);
        cmd.Set("@PassagerAntal", grund?.PassagerAntal);
        cmd.Set("@SaettevognTilladtAkselTryk", grund?.SaettevognTilladtAkselTryk);
        cmd.Set("@SiddepladserMaksimum", grund?.SiddepladserMaksimum);
        cmd.Set("@SiddepladserMinimum", grund?.SiddepladserMinimum);
        cmd.Set("@SkammelBelastning", grund?.SkammelBelastning);
        cmd.Set("@SkatteAkselAntal", grund?.SkatteAkselAntal);
        cmd.Set("@SkatteAkselTryk", grund?.SkatteAkselTryk);
        cmd.Set("@SporviddenBagest", grund?.SporviddenBagest);
        cmd.Set("@SporviddenForrest", grund?.SporviddenForrest);
        cmd.Set("@StaapladserMinimum", grund?.StaapladserMinimum);
        cmd.Set("@VVaerdiLuft", grund?.VVaerdiLuft);
        cmd.Set("@VVaerdiMekanisk", grund?.VVaerdiMekanisk);
        cmd.Set("@VeteranKoeretoejOriginal", grund?.VeteranKoeretoejOriginal);
        cmd.Set("@VogntogVaegt", grund?.VogntogVaegt);
        cmd.Set("@FaelgDaek", grund?.FaelgDaek);
        cmd.Set("@Fabrikant", grund?.Fabrikant);
        cmd.Set("@Er30PctVarevogn", grund?.Er30PctVarevogn);
        cmd.Set("@MaerkeNummer", betegnelse?.MaerkeTypeNummer);
        cmd.Set("@MaerkeNavn", betegnelse?.MaerkeTypeNavn);
        cmd.Set("@ModelNummer", betegnelse?.Model?.Nummer);
        cmd.Set("@ModelNavn", betegnelse?.Model?.Navn);
        cmd.Set("@VariantNummer", betegnelse?.Variant?.Nummer);
        cmd.Set("@VariantNavn", betegnelse?.Variant?.Navn);
        cmd.Set("@TypeNummer", betegnelse?.Type?.Nummer);
        cmd.Set("@TypeNavn", betegnelse?.Type?.Navn);
        cmd.Set("@FarveNummer", farve?.Nummer);
        cmd.Set("@FarveNavn", farve?.Navn);
        cmd.Set("@KarrosseriNavn", karrosseri?.Navn);
        cmd.Set("@NormNummer", norm?.Nummer);
        cmd.Set("@NormNavn", norm?.Navn);
        cmd.Set("@MiljoeEmissionCO", miljoe?.EmissionCO);
        cmd.Set("@MiljoeEmissionHCPlusNOX", miljoe?.EmissionHCPlusNOX);
        cmd.Set("@MiljoeEmissionNOX", miljoe?.EmissionNOX);
        cmd.Set("@MiljoeNyttelastvaerdi", miljoe?.Nyttelastvaerdi);
        cmd.Set("@MiljoePartikelFilter", miljoe?.PartikelFilter);
        cmd.Set("@MiljoePartikler", miljoe?.Partikler);
        cmd.Set("@MiljoeRoegtaethed", miljoe?.Roegtaethed);
        cmd.Set("@MiljoeRoegtaethedOmdrejningstal", miljoe?.RoegtaethedOmdrejningstal);
        cmd.Set("@MiljoeTungtNulEmissionKoeretoej", miljoe?.TungtNulEmissionKoeretoej);
        cmd.Set("@MotorCylinderAntal", motor?.CylinderAntal);
        cmd.Set("@MotorSlagVolumen", motor?.SlagVolumen);
        cmd.Set("@MotorSlagVolumenIkkeTilgaengelig", motor?.SlagVolumenIkkeTilgaengelig);
        cmd.Set("@MotorStoersteEffekt", motor?.StoersteEffekt);
        cmd.Set("@MotorStoersteEffektIkkeTilgaengelig", motor?.StoersteEffektIkkeTilgaengelig);
        cmd.Set("@MotorKilometerstand", motor?.Kilometerstand);
        cmd.Set("@MotorKilometerstandDokumentation", motor?.KilometerstandDokumentation);
        cmd.Set("@MotorKilometerstandIkkeTilgaengelig", motor?.KilometerstandIkkeTilgaengelig);
        cmd.Set("@MotorInnovativTeknik", motor?.InnovativTeknik);
        cmd.Set("@MotorInnovativTeknikAntal", motor?.InnovativTeknikAntal);
        cmd.Set("@MotorKoerselStoej", motor?.KoerselStoej);
        cmd.Set("@MotorStandStoej", motor?.StandStoej);
        cmd.Set("@MotorStandStoejOmdrejningstal", motor?.StandStoejOmdrejningstal);
        cmd.Set("@MotorBraendselscelle", motor?.Braendselscelle);
        cmd.Set("@MotorMaerkning", motor?.Maerkning);
        cmd.Set("@SynSynsType", syn?.SynsType);
        cmd.Set("@SynSynsDato", syn?.SynsDato);
        cmd.Set("@SynSynsResultat", syn?.SynsResultat);
        cmd.Set("@SynStatus", syn?.SynStatus);
        cmd.Set("@SynStatusDato", syn?.SynStatusDato);
        cmd.Set("@RegistreringStatus", v.KoeretoejRegistreringStatus);
        cmd.Set("@RegistreringStatusDato", v.KoeretoejRegistreringStatusDato);

        cmd.Execute();
    }

    private void WriteAnvendelseList(StatistikXml v, long rowId)
    {
        var items = v.KoeretoejAnvendelseSamlingStruktur?.KoeretoejAnvendelseSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var s = item.Struktur;
            if (s is null)
                continue;

            _insertAnvendelse.Set("@KoeretoejIdent", v.KoeretoejIdent);
            _insertAnvendelse.Set("@AnvendelseNummer", s.Nummer);
            _insertAnvendelse.Set("@AnvendelseNavn", s.Navn);
            _insertAnvendelse.Set(ParentRowIdParameter, rowId);
            _insertAnvendelse.Execute();
        }
    }

    private void WriteSupplerendeKarrosseriList(StatistikXml v, long rowId)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejSupplerendeKarrosseriSamlingStruktur?.KoeretoejSupplerendeKarrosseriSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var t = item.TypeStruktur;
            if (t is null)
                continue;

            _insertSupplerendeKarrosseri.Set("@KoeretoejIdent", v.KoeretoejIdent);
            _insertSupplerendeKarrosseri.Set("@TypeNummer", t.Nummer);
            _insertSupplerendeKarrosseri.Set("@TypeNavn", t.Navn);
            _insertSupplerendeKarrosseri.Set(ParentRowIdParameter, rowId);
            _insertSupplerendeKarrosseri.Execute();
        }
    }

    private void WriteDrivmiddelList(StatistikXml v, long rowId)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejMotorStruktur?.KoeretoejDrivmiddelSamlingStruktur?.KoeretoejDrivmiddelSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var d = item.DrivmiddelStruktur;
            if (d is null)
                continue;

            _insertDrivmiddel.Set("@KoeretoejIdent", v.KoeretoejIdent);
            _insertDrivmiddel.Set("@DrivkraftTypeNummer", d.DrivkraftTypeStruktur?.Nummer);
            _insertDrivmiddel.Set("@DrivkraftTypeNavn", d.DrivkraftTypeStruktur?.Navn);
            _insertDrivmiddel.Set("@KmPerLiter", d.KoeretoejBraendstofStruktur?.KmPerLiter);
            _insertDrivmiddel.Set("@CO2Udslip", d.KoeretoejBraendstofStruktur?.CO2Udslip);
            _insertDrivmiddel.Set("@ElektriskForbrug", d.KoeretoejElforbrugStruktur?.ElektriskForbrug);
            _insertDrivmiddel.Set("@MaaleNormNummer", d.MaaleNormStruktur?.Nummer);
            _insertDrivmiddel.Set("@MaaleNormNavn", d.MaaleNormStruktur?.Navn);
            _insertDrivmiddel.Set("@ErPrimaer", d.DrivmiddelPrimaer);
            _insertDrivmiddel.Set(ParentRowIdParameter, rowId);
            _insertDrivmiddel.Execute();
        }
    }

    private void WriteUdstyrList(StatistikXml v, long rowId)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejUdstyrSamlingStruktur?.KoeretoejUdstyrSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var u = item.UdstyrStruktur;
            if (u is null)
                continue;

            _insertUdstyr.Set("@KoeretoejIdent", v.KoeretoejIdent);
            _insertUdstyr.Set("@UdstyrTypeNummer", u.TypeStruktur?.Nummer);
            _insertUdstyr.Set("@UdstyrTypeNavn", u.TypeStruktur?.Navn);
            _insertUdstyr.Set("@Antal", u.Antal);
            _insertUdstyr.Set("@VisesVedSyn", u.TypeStruktur?.VisesVedSyn);
            _insertUdstyr.Set("@VisesVedForespoergsel", u.TypeStruktur?.VisesVedForespoergsel);
            _insertUdstyr.Set("@VisesVedStandardOprettelse", u.TypeStruktur?.VisesVedStandardOprettelse);
            _insertUdstyr.Set(ParentRowIdParameter, rowId);
            _insertUdstyr.Execute();
        }
    }

    private void WriteBlokeringAarsagList(StatistikXml v, long rowId)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejBlokeringAarsagListeStruktur?.KoeretoejBlokeringAarsagListe?.KoeretoejBlokeringAarsag;
        if (items is null)
            return;

        foreach (var a in items)
        {
            _insertBlokeringAarsag.Set("@KoeretoejIdent", v.KoeretoejIdent);
            _insertBlokeringAarsag.Set("@TypeNummer", a.TypeNummer);
            _insertBlokeringAarsag.Set("@TypeNavn", a.TypeNavn);
            _insertBlokeringAarsag.Set(ParentRowIdParameter, rowId);
            _insertBlokeringAarsag.Execute();
        }
    }

    private void WriteTilladelseList(StatistikXml v, long rowId)
    {
        var items = v.TilladelseSamling?.Tilladelse;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var t = item.TilladelseStruktur;
            if (t is null)
                continue;

            var reference = t.TypeDetaljeValg?.VariabelKombination?.KoeretoejGenerelIdentifikatorStruktur?.Valg?.KoeretoejIdent;

            _insertTilladelse.Set("@KoeretoejIdent", v.KoeretoejIdent);
            _insertTilladelse.Set("@GyldigFra", t.GyldigFra);
            _insertTilladelse.Set("@Kommentar", t.Kommentar);
            _insertTilladelse.Set("@TypeNummer", t.TypeStruktur?.Nummer);
            _insertTilladelse.Set("@TypeNavn", t.TypeStruktur?.Navn);
            _insertTilladelse.Set("@DetaljeReferenceKoeretoejIdent", reference);
            _insertTilladelse.Set(ParentRowIdParameter, rowId);
            _insertTilladelse.Execute();
        }
    }

    public void Dispose()
    {
        // Still open only when the import failed. The half-built file is deleted then, so a failing rollback (with
        // journal_mode=OFF, SQLite may already have abandoned the transaction) must not hide the original error.
        try
        {
            _transaction?.Dispose();
        }
        catch (SqliteException)
        {
        }

        _findKoeretoej.Dispose();
        _deleteKoeretoej.Dispose();
        _insertKoeretoej.Dispose();
        _insertAnvendelse.Dispose();
        _insertSupplerendeKarrosseri.Dispose();
        _insertDrivmiddel.Dispose();
        _insertUdstyr.Dispose();
        _insertBlokeringAarsag.Dispose();
        _insertTilladelse.Dispose();
    }
}
