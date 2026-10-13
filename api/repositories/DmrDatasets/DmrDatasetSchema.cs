using Microsoft.Data.Sqlite;

namespace api.Repositories.DmrDatasets;

/// <summary>
/// The SQLite schema of a DMR dataset file (<c>app_dbs/dmr_&lt;date&gt;.db</c>). The column lists drive both
/// <c>CREATE TABLE</c> and <c>INSERT</c>, so the two can never drift apart.
/// </summary>
internal static class DmrDatasetSchema
{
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

    public static void CreateTables(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = string.Join('\n',
            BuildCreateTableSql("Koeretoej", KoeretoejColumns),
            BuildCreateTableSql("KoeretoejAnvendelse", AnvendelseColumns),
            "CREATE INDEX IX_KoeretoejAnvendelse_KoeretoejIdent ON KoeretoejAnvendelse(KoeretoejIdent);",
            BuildCreateTableSql("KoeretoejSupplerendeKarrosseri", SupplerendeKarrosseriColumns),
            "CREATE INDEX IX_KoeretoejSupplerendeKarrosseri_KoeretoejIdent ON KoeretoejSupplerendeKarrosseri(KoeretoejIdent);",
            BuildCreateTableSql("KoeretoejDrivmiddel", DrivmiddelColumns),
            "CREATE INDEX IX_KoeretoejDrivmiddel_KoeretoejIdent ON KoeretoejDrivmiddel(KoeretoejIdent);",
            BuildCreateTableSql("KoeretoejUdstyr", UdstyrColumns),
            "CREATE INDEX IX_KoeretoejUdstyr_KoeretoejIdent ON KoeretoejUdstyr(KoeretoejIdent);",
            BuildCreateTableSql("KoeretoejBlokeringAarsag", BlokeringAarsagColumns),
            "CREATE INDEX IX_KoeretoejBlokeringAarsag_KoeretoejIdent ON KoeretoejBlokeringAarsag(KoeretoejIdent);",
            BuildCreateTableSql("KoeretoejTilladelse", TilladelseColumns),
            "CREATE INDEX IX_KoeretoejTilladelse_KoeretoejIdent ON KoeretoejTilladelse(KoeretoejIdent);");
        command.ExecuteNonQuery();
    }

    /// <summary>Builds <c>Koeretoej</c>'s two lookup indexes (for vehicle lookups) after
    /// every row is already in, rather than maintaining their B-trees incrementally across ~20 million
    /// individual inserts — see the comment where this is called from <c>DmrDatasetRepository.ImportToSqlite</c>.</summary>
    public static void CreateLookupIndexes(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            "CREATE INDEX IX_Koeretoej_RegistreringNummer ON Koeretoej(RegistreringNummer);\n" +
            "CREATE INDEX IX_Koeretoej_StelNummer ON Koeretoej(StelNummer);";
        command.ExecuteNonQuery();
    }

    public static string BuildCreateTableSql(string table, (string Name, string SqlType)[] columns) =>
        $"CREATE TABLE {table} ({string.Join(", ", columns.Select(c => $"{c.Name} {c.SqlType}"))});";

    public static string BuildInsertSql(string table, (string Name, string SqlType)[] columns) =>
        $"INSERT INTO {table} ({string.Join(", ", columns.Select(c => c.Name))}) " +
        $"VALUES ({string.Join(", ", columns.Select(c => "@" + c.Name))});";

    public static SqliteCommand BuildInsertCommand(SqliteConnection connection, string table, (string Name, string SqlType)[] columns)
    {
        var command = connection.CreateCommand();
        command.CommandText = BuildInsertSql(table, columns);
        foreach (var column in columns)
            command.Parameters.Add(new SqliteParameter("@" + column.Name, DBNull.Value));
        return command;
    }

    /// <summary>A "delete every row for this vehicle" command for one table — used only by
    /// <see cref="VehicleBatchWriter"/>'s duplicate-<c>KoeretoejIdent</c> handling (see
    /// <see cref="VehicleBatchWriter.Add"/>), never on the normal per-vehicle path.</summary>
    public static SqliteCommand BuildDeleteCommand(SqliteConnection connection, string table)
    {
        var command = connection.CreateCommand();
        command.CommandText = $"DELETE FROM {table} WHERE KoeretoejIdent = @KoeretoejIdent;";
        command.Parameters.Add(new SqliteParameter("@KoeretoejIdent", DBNull.Value));
        return command;
    }

    public static void SetParam(SqliteCommand command, string name, object? value) =>
        command.Parameters[name]!.Value = value ?? (object)DBNull.Value;
}
