using api.Repositories.DmrDatasets.Dtos.Xml;
using Microsoft.Data.Sqlite;
using static api.Repositories.DmrDatasets.DmrDatasetSchema;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// Owns one prepared, reusable <see cref="SqliteCommand"/> per table and batches vehicles into
/// transactions of <c>batchSize</c> records — both are what make writing millions of rows fast:
/// preparing each INSERT once instead of per row, and committing many rows per transaction instead of
/// one. Only ever used from the single writer thread in <c>DmrDatasetRepository.ImportToSqlite</c>.
/// </summary>
internal sealed class VehicleBatchWriter : IDisposable
{
    /// <summary>SQLite primary result code for a constraint violation (<c>SQLITE_CONSTRAINT</c>).
    /// <c>KoeretoejIdent</c> is the only constrained column anywhere in this schema (it's the
    /// <c>Koeretoej</c> table's primary key — see <see cref="DmrDatasetSchema.KoeretoejColumns"/>), so seeing this code
    /// while inserting into <c>Koeretoej</c> can only mean one thing: the export listed the same
    /// vehicle more than once. Seen for real on a full production run — a dense burst of thousands of
    /// repeated <c>KoeretoejIdent</c> values, several million records into a ~120 GB export (see
    /// Documents/DmrDatasets.md "Kendte huller").</summary>
    private const int SqliteConstraintViolationErrorCode = 19;

    private readonly SqliteConnection _connection;
    private readonly int _batchSize;
    private readonly SqliteCommand _insertKoeretoej;
    private readonly SqliteCommand _insertAnvendelse;
    private readonly SqliteCommand _insertSupplerendeKarrosseri;
    private readonly SqliteCommand _insertDrivmiddel;
    private readonly SqliteCommand _insertUdstyr;
    private readonly SqliteCommand _insertBlokeringAarsag;
    private readonly SqliteCommand _insertTilladelse;

    // One DELETE per table, all keyed on KoeretoejIdent — only ever used by the duplicate-KoeretoejIdent
    // path in Add() below, to fully wipe a vehicle (main row + every child row) before re-inserting it
    // fresh so the newer occurrence in the file wins outright, never mixing with the stale child rows
    // of the earlier occurrence.
    private readonly SqliteCommand _deleteKoeretoej;
    private readonly SqliteCommand _deleteAnvendelse;
    private readonly SqliteCommand _deleteSupplerendeKarrosseri;
    private readonly SqliteCommand _deleteDrivmiddel;
    private readonly SqliteCommand _deleteUdstyr;
    private readonly SqliteCommand _deleteBlokeringAarsag;
    private readonly SqliteCommand _deleteTilladelse;

    private SqliteTransaction? _transaction;
    private int _pending;

    public VehicleBatchWriter(SqliteConnection connection, int batchSize)
    {
        _connection = connection;
        _batchSize = batchSize;

        _insertKoeretoej = BuildInsertCommand(connection, "Koeretoej", KoeretoejColumns);
        _insertAnvendelse = BuildInsertCommand(connection, "KoeretoejAnvendelse", AnvendelseColumns);
        _insertSupplerendeKarrosseri = BuildInsertCommand(connection, "KoeretoejSupplerendeKarrosseri", SupplerendeKarrosseriColumns);
        _insertDrivmiddel = BuildInsertCommand(connection, "KoeretoejDrivmiddel", DrivmiddelColumns);
        _insertUdstyr = BuildInsertCommand(connection, "KoeretoejUdstyr", UdstyrColumns);
        _insertBlokeringAarsag = BuildInsertCommand(connection, "KoeretoejBlokeringAarsag", BlokeringAarsagColumns);
        _insertTilladelse = BuildInsertCommand(connection, "KoeretoejTilladelse", TilladelseColumns);

        _deleteKoeretoej = BuildDeleteCommand(connection, "Koeretoej");
        _deleteAnvendelse = BuildDeleteCommand(connection, "KoeretoejAnvendelse");
        _deleteSupplerendeKarrosseri = BuildDeleteCommand(connection, "KoeretoejSupplerendeKarrosseri");
        _deleteDrivmiddel = BuildDeleteCommand(connection, "KoeretoejDrivmiddel");
        _deleteUdstyr = BuildDeleteCommand(connection, "KoeretoejUdstyr");
        _deleteBlokeringAarsag = BuildDeleteCommand(connection, "KoeretoejBlokeringAarsag");
        _deleteTilladelse = BuildDeleteCommand(connection, "KoeretoejTilladelse");

        BeginBatch();
    }

    public void Add(StatistikXml vehicle)
    {
        try
        {
            WriteKoeretoej(vehicle);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == SqliteConstraintViolationErrorCode)
        {
            // Duplicate KoeretoejIdent — see SqliteConstraintViolationErrorCode above. This is the rare
            // path (a handful of thousand times across tens of millions of vehicles, going by the one
            // full run that hit it), so paying for a full delete-then-reinsert only here, instead of on
            // every single vehicle, is what keeps the normal one-row-per-vehicle path free of any added
            // cost. The transaction itself is unaffected by SQLite's default ABORT conflict resolution
            // above — it aborts just the failed INSERT, so the DELETEs and retry below still run inside
            // the same batch transaction as everything else.
            // Non-null: the caller (DmrDatasetRepository.ImportToSqlite's loop) already skips any vehicle with a null/empty
            // KoeretoejIdent before ever reaching Add(), so WriteKoeretoej could only have failed on
            // this constraint with a real value here.
            DeleteVehicle(vehicle.KoeretoejIdent!);
            WriteKoeretoej(vehicle);
        }

        WriteAnvendelseList(vehicle);
        WriteSupplerendeKarrosseriList(vehicle);
        WriteDrivmiddelList(vehicle);
        WriteUdstyrList(vehicle);
        WriteBlokeringAarsagList(vehicle);
        WriteTilladelseList(vehicle);

        if (++_pending >= _batchSize)
        {
            CommitBatch();
            BeginBatch();
        }
    }

    public void Flush()
    {
        if (_pending > 0)
            CommitBatch();
    }

    private void DeleteVehicle(string koeretoejIdent)
    {
        ExecuteDelete(_deleteKoeretoej, koeretoejIdent);
        ExecuteDelete(_deleteAnvendelse, koeretoejIdent);
        ExecuteDelete(_deleteSupplerendeKarrosseri, koeretoejIdent);
        ExecuteDelete(_deleteDrivmiddel, koeretoejIdent);
        ExecuteDelete(_deleteUdstyr, koeretoejIdent);
        ExecuteDelete(_deleteBlokeringAarsag, koeretoejIdent);
        ExecuteDelete(_deleteTilladelse, koeretoejIdent);
    }

    private static void ExecuteDelete(SqliteCommand command, string koeretoejIdent)
    {
        command.Parameters["@KoeretoejIdent"]!.Value = koeretoejIdent;
        command.ExecuteNonQuery();
    }

    private void BeginBatch()
    {
        _transaction = _connection.BeginTransaction();
        _insertKoeretoej.Transaction = _transaction;
        _insertAnvendelse.Transaction = _transaction;
        _insertSupplerendeKarrosseri.Transaction = _transaction;
        _insertDrivmiddel.Transaction = _transaction;
        _insertUdstyr.Transaction = _transaction;
        _insertBlokeringAarsag.Transaction = _transaction;
        _insertTilladelse.Transaction = _transaction;
        _deleteKoeretoej.Transaction = _transaction;
        _deleteAnvendelse.Transaction = _transaction;
        _deleteSupplerendeKarrosseri.Transaction = _transaction;
        _deleteDrivmiddel.Transaction = _transaction;
        _deleteUdstyr.Transaction = _transaction;
        _deleteBlokeringAarsag.Transaction = _transaction;
        _deleteTilladelse.Transaction = _transaction;
    }

    private void CommitBatch()
    {
        _transaction!.Commit();
        _transaction.Dispose();
        _transaction = null;
        _pending = 0;
    }

    private void WriteKoeretoej(StatistikXml v)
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
        SetParam(cmd, "@KoeretoejIdent", v.KoeretoejIdent);
        SetParam(cmd, "@KoeretoejArtNummer", v.KoeretoejArtNummer);
        SetParam(cmd, "@KoeretoejArtNavn", v.KoeretoejArtNavn);
        SetParam(cmd, "@AnvendelseNummer", anvendelse?.Nummer);
        SetParam(cmd, "@AnvendelseNavn", anvendelse?.Navn);
        SetParam(cmd, "@LeasingGyldigFra", v.LeasingGyldigFra);
        SetParam(cmd, "@LeasingGyldigTil", v.LeasingGyldigTil);
        SetParam(cmd, "@RegistreringNummer", v.RegistreringNummerNummer);
        SetParam(cmd, "@RegistreringNummerRettighedGyldigFra", v.RegistreringNummerRettighedGyldigFra);
        SetParam(cmd, "@RegistreringNummerRettighedGyldigTil", v.RegistreringNummerRettighedGyldigTil);
        SetParam(cmd, "@RegistreringNummerUdloebDato", v.RegistreringNummerUdloebDato);
        SetParam(cmd, "@OprettetUdFra", grund?.OprettetUdFra);
        SetParam(cmd, "@Status", grund?.Status);
        SetParam(cmd, "@StatusDato", grund?.StatusDato);
        SetParam(cmd, "@FoersteRegistreringDato", grund?.FoersteRegistreringDato);
        SetParam(cmd, "@StelNummer", grund?.StelNummer);
        SetParam(cmd, "@StelNummerAnbringelse", grund?.StelNummerAnbringelse);
        SetParam(cmd, "@TotalVaegt", grund?.TotalVaegt);
        SetParam(cmd, "@EgenVaegt", grund?.EgenVaegt);
        SetParam(cmd, "@TekniskTotalVaegt", grund?.TekniskTotalVaegt);
        SetParam(cmd, "@AkselAntal", grund?.AkselAntal);
        SetParam(cmd, "@AkselAfstand", grund?.AkselAfstand);
        SetParam(cmd, "@StoersteAkselTryk", grund?.StoersteAkselTryk);
        SetParam(cmd, "@TilkoblingMulighed", grund?.TilkoblingMulighed);
        SetParam(cmd, "@TilkoblingsvaegtUdenBremser", grund?.TilkoblingsvaegtUdenBremser);
        SetParam(cmd, "@TilkoblingsvaegtMedBremser", grund?.TilkoblingsvaegtMedBremser);
        SetParam(cmd, "@TypeAnmeldelseNummer", grund?.TypeAnmeldelseNummer);
        SetParam(cmd, "@TypeGodkendelseNummer", grund?.TypeGodkendelseNummer);
        SetParam(cmd, "@TypegodkendtKategori", grund?.TypegodkendtKategori);
        SetParam(cmd, "@EUVariant", grund?.EUVariant);
        SetParam(cmd, "@EUVersion", grund?.EUVersion);
        SetParam(cmd, "@Kommentar", grund?.Kommentar);
        SetParam(cmd, "@AntalDoere", grund?.AntalDoere);
        SetParam(cmd, "@AntalGear", grund?.AntalGear);
        SetParam(cmd, "@Trafikskade", grund?.Trafikskade);
        SetParam(cmd, "@NCAPTest", grund?.NCAPTest);
        SetParam(cmd, "@Koeretoejstand", grund?.Koeretoejstand);
        SetParam(cmd, "@TraekkendeAksler", grund?.TraekkendeAksler);
        SetParam(cmd, "@EgnetTilTaxi", grund?.EgnetTilTaxi);
        SetParam(cmd, "@KoereklarVaegtMaksimum", grund?.KoereklarVaegtMaksimum);
        SetParam(cmd, "@KoereklarVaegtMinimum", grund?.KoereklarVaegtMinimum);
        SetParam(cmd, "@MaksimumHastighed", grund?.MaksimumHastighed);
        SetParam(cmd, "@ModelAar", grund?.ModelAar);
        SetParam(cmd, "@OevrigtUdstyr", grund?.OevrigtUdstyr);
        SetParam(cmd, "@PaahaengVognTotalVaegt", grund?.PaahaengVognTotalVaegt);
        SetParam(cmd, "@PassagerAntal", grund?.PassagerAntal);
        SetParam(cmd, "@SaettevognTilladtAkselTryk", grund?.SaettevognTilladtAkselTryk);
        SetParam(cmd, "@SiddepladserMaksimum", grund?.SiddepladserMaksimum);
        SetParam(cmd, "@SiddepladserMinimum", grund?.SiddepladserMinimum);
        SetParam(cmd, "@SkammelBelastning", grund?.SkammelBelastning);
        SetParam(cmd, "@SkatteAkselAntal", grund?.SkatteAkselAntal);
        SetParam(cmd, "@SkatteAkselTryk", grund?.SkatteAkselTryk);
        SetParam(cmd, "@SporviddenBagest", grund?.SporviddenBagest);
        SetParam(cmd, "@SporviddenForrest", grund?.SporviddenForrest);
        SetParam(cmd, "@StaapladserMinimum", grund?.StaapladserMinimum);
        SetParam(cmd, "@VVaerdiLuft", grund?.VVaerdiLuft);
        SetParam(cmd, "@VVaerdiMekanisk", grund?.VVaerdiMekanisk);
        SetParam(cmd, "@VeteranKoeretoejOriginal", grund?.VeteranKoeretoejOriginal);
        SetParam(cmd, "@VogntogVaegt", grund?.VogntogVaegt);
        SetParam(cmd, "@FaelgDaek", grund?.FaelgDaek);
        SetParam(cmd, "@Fabrikant", grund?.Fabrikant);
        SetParam(cmd, "@Er30PctVarevogn", grund?.Er30PctVarevogn);
        SetParam(cmd, "@MaerkeNummer", betegnelse?.MaerkeTypeNummer);
        SetParam(cmd, "@MaerkeNavn", betegnelse?.MaerkeTypeNavn);
        SetParam(cmd, "@ModelNummer", betegnelse?.Model?.Nummer);
        SetParam(cmd, "@ModelNavn", betegnelse?.Model?.Navn);
        SetParam(cmd, "@VariantNummer", betegnelse?.Variant?.Nummer);
        SetParam(cmd, "@VariantNavn", betegnelse?.Variant?.Navn);
        SetParam(cmd, "@TypeNummer", betegnelse?.Type?.Nummer);
        SetParam(cmd, "@TypeNavn", betegnelse?.Type?.Navn);
        SetParam(cmd, "@FarveNummer", farve?.Nummer);
        SetParam(cmd, "@FarveNavn", farve?.Navn);
        SetParam(cmd, "@KarrosseriNavn", karrosseri?.Navn);
        SetParam(cmd, "@NormNummer", norm?.Nummer);
        SetParam(cmd, "@NormNavn", norm?.Navn);
        SetParam(cmd, "@MiljoeEmissionCO", miljoe?.EmissionCO);
        SetParam(cmd, "@MiljoeEmissionHCPlusNOX", miljoe?.EmissionHCPlusNOX);
        SetParam(cmd, "@MiljoeEmissionNOX", miljoe?.EmissionNOX);
        SetParam(cmd, "@MiljoeNyttelastvaerdi", miljoe?.Nyttelastvaerdi);
        SetParam(cmd, "@MiljoePartikelFilter", miljoe?.PartikelFilter);
        SetParam(cmd, "@MiljoePartikler", miljoe?.Partikler);
        SetParam(cmd, "@MiljoeRoegtaethed", miljoe?.Roegtaethed);
        SetParam(cmd, "@MiljoeRoegtaethedOmdrejningstal", miljoe?.RoegtaethedOmdrejningstal);
        SetParam(cmd, "@MiljoeTungtNulEmissionKoeretoej", miljoe?.TungtNulEmissionKoeretoej);
        SetParam(cmd, "@MotorCylinderAntal", motor?.CylinderAntal);
        SetParam(cmd, "@MotorSlagVolumen", motor?.SlagVolumen);
        SetParam(cmd, "@MotorSlagVolumenIkkeTilgaengelig", motor?.SlagVolumenIkkeTilgaengelig);
        SetParam(cmd, "@MotorStoersteEffekt", motor?.StoersteEffekt);
        SetParam(cmd, "@MotorStoersteEffektIkkeTilgaengelig", motor?.StoersteEffektIkkeTilgaengelig);
        SetParam(cmd, "@MotorKilometerstand", motor?.Kilometerstand);
        SetParam(cmd, "@MotorKilometerstandDokumentation", motor?.KilometerstandDokumentation);
        SetParam(cmd, "@MotorKilometerstandIkkeTilgaengelig", motor?.KilometerstandIkkeTilgaengelig);
        SetParam(cmd, "@MotorInnovativTeknik", motor?.InnovativTeknik);
        SetParam(cmd, "@MotorInnovativTeknikAntal", motor?.InnovativTeknikAntal);
        SetParam(cmd, "@MotorKoerselStoej", motor?.KoerselStoej);
        SetParam(cmd, "@MotorStandStoej", motor?.StandStoej);
        SetParam(cmd, "@MotorStandStoejOmdrejningstal", motor?.StandStoejOmdrejningstal);
        SetParam(cmd, "@MotorBraendselscelle", motor?.Braendselscelle);
        SetParam(cmd, "@MotorMaerkning", motor?.Maerkning);
        SetParam(cmd, "@SynSynsType", syn?.SynsType);
        SetParam(cmd, "@SynSynsDato", syn?.SynsDato);
        SetParam(cmd, "@SynSynsResultat", syn?.SynsResultat);
        SetParam(cmd, "@SynStatus", syn?.SynStatus);
        SetParam(cmd, "@SynStatusDato", syn?.SynStatusDato);
        SetParam(cmd, "@RegistreringStatus", v.KoeretoejRegistreringStatus);
        SetParam(cmd, "@RegistreringStatusDato", v.KoeretoejRegistreringStatusDato);

        cmd.ExecuteNonQuery();
    }

    private void WriteAnvendelseList(StatistikXml v)
    {
        var items = v.KoeretoejAnvendelseSamlingStruktur?.KoeretoejAnvendelseSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var s = item.Struktur;
            if (s is null)
                continue;

            SetParam(_insertAnvendelse, "@KoeretoejIdent", v.KoeretoejIdent);
            SetParam(_insertAnvendelse, "@AnvendelseNummer", s.Nummer);
            SetParam(_insertAnvendelse, "@AnvendelseNavn", s.Navn);
            _insertAnvendelse.ExecuteNonQuery();
        }
    }

    private void WriteSupplerendeKarrosseriList(StatistikXml v)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejSupplerendeKarrosseriSamlingStruktur?.KoeretoejSupplerendeKarrosseriSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var t = item.TypeStruktur;
            if (t is null)
                continue;

            SetParam(_insertSupplerendeKarrosseri, "@KoeretoejIdent", v.KoeretoejIdent);
            SetParam(_insertSupplerendeKarrosseri, "@TypeNummer", t.Nummer);
            SetParam(_insertSupplerendeKarrosseri, "@TypeNavn", t.Navn);
            _insertSupplerendeKarrosseri.ExecuteNonQuery();
        }
    }

    private void WriteDrivmiddelList(StatistikXml v)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejMotorStruktur?.KoeretoejDrivmiddelSamlingStruktur?.KoeretoejDrivmiddelSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var d = item.DrivmiddelStruktur;
            if (d is null)
                continue;

            SetParam(_insertDrivmiddel, "@KoeretoejIdent", v.KoeretoejIdent);
            SetParam(_insertDrivmiddel, "@DrivkraftTypeNummer", d.DrivkraftTypeStruktur?.Nummer);
            SetParam(_insertDrivmiddel, "@DrivkraftTypeNavn", d.DrivkraftTypeStruktur?.Navn);
            SetParam(_insertDrivmiddel, "@KmPerLiter", d.KoeretoejBraendstofStruktur?.KmPerLiter);
            SetParam(_insertDrivmiddel, "@CO2Udslip", d.KoeretoejBraendstofStruktur?.CO2Udslip);
            SetParam(_insertDrivmiddel, "@ElektriskForbrug", d.KoeretoejElforbrugStruktur?.ElektriskForbrug);
            SetParam(_insertDrivmiddel, "@MaaleNormNummer", d.MaaleNormStruktur?.Nummer);
            SetParam(_insertDrivmiddel, "@MaaleNormNavn", d.MaaleNormStruktur?.Navn);
            SetParam(_insertDrivmiddel, "@ErPrimaer", d.DrivmiddelPrimaer);
            _insertDrivmiddel.ExecuteNonQuery();
        }
    }

    private void WriteUdstyrList(StatistikXml v)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejUdstyrSamlingStruktur?.KoeretoejUdstyrSamling;
        if (items is null)
            return;

        foreach (var item in items)
        {
            var u = item.UdstyrStruktur;
            if (u is null)
                continue;

            SetParam(_insertUdstyr, "@KoeretoejIdent", v.KoeretoejIdent);
            SetParam(_insertUdstyr, "@UdstyrTypeNummer", u.TypeStruktur?.Nummer);
            SetParam(_insertUdstyr, "@UdstyrTypeNavn", u.TypeStruktur?.Navn);
            SetParam(_insertUdstyr, "@Antal", u.Antal);
            SetParam(_insertUdstyr, "@VisesVedSyn", u.TypeStruktur?.VisesVedSyn);
            SetParam(_insertUdstyr, "@VisesVedForespoergsel", u.TypeStruktur?.VisesVedForespoergsel);
            SetParam(_insertUdstyr, "@VisesVedStandardOprettelse", u.TypeStruktur?.VisesVedStandardOprettelse);
            _insertUdstyr.ExecuteNonQuery();
        }
    }

    private void WriteBlokeringAarsagList(StatistikXml v)
    {
        var items = v.KoeretoejOplysningGrundStruktur?.KoeretoejBlokeringAarsagListeStruktur?.KoeretoejBlokeringAarsagListe?.KoeretoejBlokeringAarsag;
        if (items is null)
            return;

        foreach (var a in items)
        {
            SetParam(_insertBlokeringAarsag, "@KoeretoejIdent", v.KoeretoejIdent);
            SetParam(_insertBlokeringAarsag, "@TypeNummer", a.TypeNummer);
            SetParam(_insertBlokeringAarsag, "@TypeNavn", a.TypeNavn);
            _insertBlokeringAarsag.ExecuteNonQuery();
        }
    }

    private void WriteTilladelseList(StatistikXml v)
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

            SetParam(_insertTilladelse, "@KoeretoejIdent", v.KoeretoejIdent);
            SetParam(_insertTilladelse, "@GyldigFra", t.GyldigFra);
            SetParam(_insertTilladelse, "@Kommentar", t.Kommentar);
            SetParam(_insertTilladelse, "@TypeNummer", t.TypeStruktur?.Nummer);
            SetParam(_insertTilladelse, "@TypeNavn", t.TypeStruktur?.Navn);
            SetParam(_insertTilladelse, "@DetaljeReferenceKoeretoejIdent", reference);
            _insertTilladelse.ExecuteNonQuery();
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _insertKoeretoej.Dispose();
        _insertAnvendelse.Dispose();
        _insertSupplerendeKarrosseri.Dispose();
        _insertDrivmiddel.Dispose();
        _insertUdstyr.Dispose();
        _insertBlokeringAarsag.Dispose();
        _insertTilladelse.Dispose();
        _deleteKoeretoej.Dispose();
        _deleteAnvendelse.Dispose();
        _deleteSupplerendeKarrosseri.Dispose();
        _deleteDrivmiddel.Dispose();
        _deleteUdstyr.Dispose();
        _deleteBlokeringAarsag.Dispose();
        _deleteTilladelse.Dispose();
    }
}
