using Microsoft.Data.Sqlite;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// The SQLite schema of a DMR dataset file (<c>app_dbs/dmr_&lt;date&gt;.db</c>). The column lists drive both
/// <c>CREATE TABLE</c> and <c>INSERT</c>, so the two can never drift apart.
/// </summary>
internal static class DmrDatasetSchema
{
    /// <summary>
    /// Extra column on every child table: the rowid of the <c>Koeretoej</c> row the child row was written with. Only
    /// the import uses it, to drop the child rows of a replaced duplicate in one pass (see
    /// <see cref="VehicleBatchWriter.Finish"/>). Lookups select the <c>*Columns</c> lists, which don't include it, so
    /// dataset files built before it existed read the same way.
    /// </summary>
    public const string ParentRowIdColumn = "KoeretoejRowId";

    public static readonly (string Name, string SqlType)[] KoeretoejColumns =
    [
        ("KoeretoejIdent", "TEXT PRIMARY KEY"),
        ("KoeretoejArtNummer", "INTEGER"),
        ("KoeretoejArtNavn", "TEXT"),
        ("AnvendelseNummer", "INTEGER"),
        ("AnvendelseNavn", "TEXT"),
        ("LeasingGyldigFra", "TEXT"),
        ("LeasingGyldigTil", "TEXT"),
        // COLLATE NOCASE on the column itself (not just the query) matters: SQLite only uses an index to
        // accelerate a COLLATE NOCASE comparison if the index's collating sequence matches — otherwise it
        // falls back to a full table scan even with IX_Koeretoej_RegistreringNummer in place. An index
        // inherits its collation from the column it's built on, so declaring it here is what makes
        // ReadKoeretoej's "WHERE RegistreringNummer = @x COLLATE NOCASE" (the primary search
        // parameter) actually hit IX_Koeretoej_RegistreringNummer.
        ("RegistreringNummer", "TEXT COLLATE NOCASE"),
        ("RegistreringNummerRettighedGyldigFra", "TEXT"),
        ("RegistreringNummerRettighedGyldigTil", "TEXT"),
        ("RegistreringNummerUdloebDato", "TEXT"),
        ("OprettetUdFra", "TEXT"),
        ("Status", "TEXT"),
        ("StatusDato", "TEXT"),
        ("FoersteRegistreringDato", "TEXT"),
        ("StelNummer", "TEXT"),
        ("StelNummerAnbringelse", "TEXT"),
        ("TotalVaegt", "INTEGER"),
        ("EgenVaegt", "INTEGER"),
        ("TekniskTotalVaegt", "INTEGER"),
        ("AkselAntal", "INTEGER"),
        ("AkselAfstand", "TEXT"),
        ("StoersteAkselTryk", "INTEGER"),
        ("TilkoblingMulighed", "INTEGER"),
        ("TilkoblingsvaegtUdenBremser", "INTEGER"),
        ("TilkoblingsvaegtMedBremser", "INTEGER"),
        ("TypeAnmeldelseNummer", "TEXT"),
        ("TypeGodkendelseNummer", "TEXT"),
        ("TypegodkendtKategori", "TEXT"),
        ("EUVariant", "TEXT"),
        ("EUVersion", "TEXT"),
        ("Kommentar", "TEXT"),
        ("AntalDoere", "INTEGER"),
        ("AntalGear", "INTEGER"),
        ("Trafikskade", "INTEGER"),
        ("NCAPTest", "INTEGER"),
        ("Koeretoejstand", "TEXT"),
        ("TraekkendeAksler", "TEXT"),
        ("EgnetTilTaxi", "INTEGER"),
        ("KoereklarVaegtMaksimum", "INTEGER"),
        ("KoereklarVaegtMinimum", "INTEGER"),
        ("MaksimumHastighed", "INTEGER"),
        ("ModelAar", "INTEGER"),
        ("OevrigtUdstyr", "TEXT"),
        ("PaahaengVognTotalVaegt", "INTEGER"),
        ("PassagerAntal", "INTEGER"),
        ("SaettevognTilladtAkselTryk", "INTEGER"),
        ("SiddepladserMaksimum", "INTEGER"),
        ("SiddepladserMinimum", "INTEGER"),
        ("SkammelBelastning", "INTEGER"),
        ("SkatteAkselAntal", "INTEGER"),
        ("SkatteAkselTryk", "INTEGER"),
        ("SporviddenBagest", "INTEGER"),
        ("SporviddenForrest", "INTEGER"),
        ("StaapladserMinimum", "INTEGER"),
        ("VVaerdiLuft", "REAL"),
        ("VVaerdiMekanisk", "REAL"),
        ("VeteranKoeretoejOriginal", "INTEGER"),
        ("VogntogVaegt", "INTEGER"),
        ("FaelgDaek", "TEXT"),
        ("Fabrikant", "TEXT"),
        ("Er30PctVarevogn", "INTEGER"),
        ("MaerkeNummer", "INTEGER"),
        ("MaerkeNavn", "TEXT"),
        ("ModelNummer", "INTEGER"),
        ("ModelNavn", "TEXT"),
        ("VariantNummer", "INTEGER"),
        ("VariantNavn", "TEXT"),
        ("TypeNummer", "INTEGER"),
        ("TypeNavn", "TEXT"),
        ("FarveNummer", "INTEGER"),
        ("FarveNavn", "TEXT"),
        ("KarrosseriNavn", "TEXT"),
        ("NormNummer", "INTEGER"),
        ("NormNavn", "TEXT"),
        ("MiljoeEmissionCO", "REAL"),
        ("MiljoeEmissionHCPlusNOX", "REAL"),
        ("MiljoeEmissionNOX", "REAL"),
        ("MiljoeNyttelastvaerdi", "REAL"),
        ("MiljoePartikelFilter", "INTEGER"),
        ("MiljoePartikler", "REAL"),
        ("MiljoeRoegtaethed", "REAL"),
        ("MiljoeRoegtaethedOmdrejningstal", "INTEGER"),
        ("MiljoeTungtNulEmissionKoeretoej", "INTEGER"),
        ("MotorCylinderAntal", "INTEGER"),
        ("MotorSlagVolumen", "REAL"),
        ("MotorSlagVolumenIkkeTilgaengelig", "INTEGER"),
        ("MotorStoersteEffekt", "REAL"),
        ("MotorStoersteEffektIkkeTilgaengelig", "INTEGER"),
        ("MotorKilometerstand", "INTEGER"),
        ("MotorKilometerstandDokumentation", "INTEGER"),
        ("MotorKilometerstandIkkeTilgaengelig", "INTEGER"),
        ("MotorInnovativTeknik", "INTEGER"),
        ("MotorInnovativTeknikAntal", "REAL"),
        ("MotorKoerselStoej", "REAL"),
        ("MotorStandStoej", "REAL"),
        ("MotorStandStoejOmdrejningstal", "INTEGER"),
        ("MotorBraendselscelle", "INTEGER"),
        ("MotorMaerkning", "TEXT"),
        ("SynSynsType", "TEXT"),
        ("SynSynsDato", "TEXT"),
        ("SynSynsResultat", "TEXT"),
        ("SynStatus", "TEXT"),
        ("SynStatusDato", "TEXT"),
        ("RegistreringStatus", "TEXT"),
        ("RegistreringStatusDato", "TEXT")
    ];

    public static readonly (string Name, string SqlType)[] AnvendelseColumns =
    [
        ("KoeretoejIdent", "TEXT"),
        ("AnvendelseNummer", "INTEGER"),
        ("AnvendelseNavn", "TEXT")
    ];

    public static readonly (string Name, string SqlType)[] SupplerendeKarrosseriColumns =
    [
        ("KoeretoejIdent", "TEXT"),
        ("TypeNummer", "INTEGER"),
        ("TypeNavn", "TEXT")
    ];

    public static readonly (string Name, string SqlType)[] DrivmiddelColumns =
    [
        ("KoeretoejIdent", "TEXT"),
        ("DrivkraftTypeNummer", "INTEGER"),
        ("DrivkraftTypeNavn", "TEXT"),
        ("KmPerLiter", "REAL"),
        ("CO2Udslip", "REAL"),
        ("ElektriskForbrug", "REAL"),
        ("MaaleNormNummer", "INTEGER"),
        ("MaaleNormNavn", "TEXT"),
        ("ErPrimaer", "INTEGER")
    ];

    public static readonly (string Name, string SqlType)[] UdstyrColumns =
    [
        ("KoeretoejIdent", "TEXT"),
        ("UdstyrTypeNummer", "INTEGER"),
        ("UdstyrTypeNavn", "TEXT"),
        ("Antal", "INTEGER"),
        ("VisesVedSyn", "INTEGER"),
        ("VisesVedForespoergsel", "INTEGER"),
        ("VisesVedStandardOprettelse", "INTEGER")
    ];

    public static readonly (string Name, string SqlType)[] BlokeringAarsagColumns =
    [
        ("KoeretoejIdent", "TEXT"),
        ("TypeNummer", "INTEGER"),
        ("TypeNavn", "TEXT")
    ];

    public static readonly (string Name, string SqlType)[] TilladelseColumns =
    [
        ("KoeretoejIdent", "TEXT"),
        ("GyldigFra", "TEXT"),
        ("Kommentar", "TEXT"),
        ("TypeNummer", "INTEGER"),
        ("TypeNavn", "TEXT"),
        ("DetaljeReferenceKoeretoejIdent", "TEXT")
    ];

    public static readonly (string Table, (string Name, string SqlType)[] Columns)[] ChildTables =
    [
        ("KoeretoejAnvendelse", AnvendelseColumns),
        ("KoeretoejSupplerendeKarrosseri", SupplerendeKarrosseriColumns),
        ("KoeretoejDrivmiddel", DrivmiddelColumns),
        ("KoeretoejUdstyr", UdstyrColumns),
        ("KoeretoejBlokeringAarsag", BlokeringAarsagColumns),
        ("KoeretoejTilladelse", TilladelseColumns)
    ];

    /// <summary>
    /// Tables only. Koeretoej's primary key is the one index maintained while rows go in — the import finds duplicates
    /// through it. Every other index comes from <see cref="CreateIndexes"/> once all rows are in: KoeretoejIdent arrives
    /// in random order, so an index maintained row by row is written at random places for the whole import.
    /// </summary>
    public static void CreateTables(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = string.Join('\n',
            ChildTables.Select(t => BuildCreateTableSql(t.Table, WithParentRowId(t.Columns)))
                .Prepend(BuildCreateTableSql("Koeretoej", KoeretoejColumns)));
        command.ExecuteNonQuery();
    }

    /// <summary>Name of <see cref="CreateSearchIndexSql"/>'s index. <c>EnsureIndexesAsync</c> checks for it.</summary>
    public const string SearchIndexName = "IX_Koeretoej_Maerke";

    /// <summary>
    /// The search index: make and model (both NOCASE, so a case-insensitive prefix range on MaerkeNavn can seek in it,
    /// and ORDER BY make, model can follow it), then the columns searches filter on below make. With those in the
    /// index, COUNT(*) and the skipped rows of a page never touch the wide Koeretoej rows. Without it, any filter on
    /// make reads the whole table (measured 27-36 s on 13 million vehicles). IF NOT EXISTS, because
    /// <c>EnsureIndexesAsync</c> adds it to dataset files built before it existed.
    /// </summary>
    public const string CreateSearchIndexSql =
        $"CREATE INDEX IF NOT EXISTS {SearchIndexName} ON Koeretoej(" +
        "MaerkeNavn COLLATE NOCASE, ModelNavn COLLATE NOCASE, Status, KoeretoejArtNavn, ModelAar);";

    /// <summary>The child tables' KoeretoejIdent indexes (lookups read child rows by it), Koeretoej's two lookup
    /// indexes and the search index, each built in one sorted pass after the load.</summary>
    public static void CreateIndexes(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = string.Join('\n',
            ChildTables.Select(t => $"CREATE INDEX IX_{t.Table}_KoeretoejIdent ON {t.Table}(KoeretoejIdent);")
                .Append("CREATE INDEX IX_Koeretoej_RegistreringNummer ON Koeretoej(RegistreringNummer);")
                .Append("CREATE INDEX IX_Koeretoej_StelNummer ON Koeretoej(StelNummer);")
                .Append(CreateSearchIndexSql));
        command.ExecuteNonQuery();
    }

    /// <summary>Name of the brand summary table. <c>EnsureIndexesAsync</c> checks for it, and <c>GetMaerkerAsync</c>
    /// computes it on the fly from <see cref="SelectMaerkeOversigtSql"/> while it is missing.</summary>
    public const string MaerkeOversigtTable = "MaerkeOversigt";

    /// <summary>
    /// One row per make: the vehicle count and the count with status Registreret. Makes that only differ in case are
    /// one row (GetAll's make filter doesn't tell them apart either), shown with the binary-smallest spelling, i.e. the
    /// most upper case one. Rows without a make are left out. A covering scan of the search index in make order, so no
    /// sorting: measured 9.7 s on 12,983,570 vehicles, which is why it is computed once per dataset and not per call.
    /// </summary>
    public const string SelectMaerkeOversigtSql =
        "SELECT MIN(MaerkeNavn) AS MaerkeNavn, COUNT(*) AS VehicleCount, SUM(Status = 'Registreret') AS RegisteredCount " +
        "FROM Koeretoej WHERE MaerkeNavn IS NOT NULL AND MaerkeNavn <> '' GROUP BY MaerkeNavn COLLATE NOCASE";

    /// <summary>Creates and fills <see cref="MaerkeOversigtTable"/>. Needs the search index to be fast. Run it in one
    /// transaction where readers can see the file, so they never see the table empty.</summary>
    public const string CreateMaerkeOversigtSql =
        $"CREATE TABLE {MaerkeOversigtTable} (MaerkeNavn TEXT NOT NULL COLLATE NOCASE PRIMARY KEY, " +
        "VehicleCount INTEGER NOT NULL, RegisteredCount INTEGER NOT NULL);\n" +
        $"INSERT INTO {MaerkeOversigtTable} (MaerkeNavn, VehicleCount, RegisteredCount) {SelectMaerkeOversigtSql};";

    /// <summary>Summaries computed from the loaded rows, after <see cref="CreateIndexes"/> (they scan the search index).</summary>
    public static void CreateSummaries(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = CreateMaerkeOversigtSql;
        command.ExecuteNonQuery();
    }

    /// <summary>A child table's columns as the import writes them: the read columns plus <see cref="ParentRowIdColumn"/>.</summary>
    public static (string Name, string SqlType)[] WithParentRowId((string Name, string SqlType)[] columns) =>
        [.. columns, (ParentRowIdColumn, "INTEGER")];

    public static string BuildCreateTableSql(string table, (string Name, string SqlType)[] columns) =>
        $"CREATE TABLE {table} ({string.Join(", ", columns.Select(c => $"{c.Name} {c.SqlType}"))});";

    public static string BuildInsertSql(string table, (string Name, string SqlType)[] columns) =>
        $"INSERT INTO {table} ({string.Join(", ", columns.Select(c => c.Name))}) " +
        $"VALUES ({string.Join(", ", columns.Select(c => "@" + c.Name))});";
}
