using api.Repositories.DmrDatasets.Dtos;
using Microsoft.Data.Sqlite;

namespace api.Repositories.DmrDatasets.Mappers;

/// <summary>
/// Maps rows from a DMR dataset file to Dtos. Reads columns by name, so the SELECT must include every column
/// in the matching <c>DmrDatasetSchema.*Columns</c> list.
/// </summary>
public static class KoeretoejMapper
{
    public static KoeretoejDto ToKoeretoejDto(this SqliteDataReader reader) => new()
    {
        KoeretoejIdent = GetNullableString(reader, "KoeretoejIdent") ?? string.Empty,
        KoeretoejArtNummer = GetNullableInt64(reader, "KoeretoejArtNummer"),
        KoeretoejArtNavn = GetNullableString(reader, "KoeretoejArtNavn"),
        AnvendelseNummer = GetNullableInt64(reader, "AnvendelseNummer"),
        AnvendelseNavn = GetNullableString(reader, "AnvendelseNavn"),
        LeasingGyldigFra = GetNullableString(reader, "LeasingGyldigFra"),
        LeasingGyldigTil = GetNullableString(reader, "LeasingGyldigTil"),
        RegistreringNummer = GetNullableString(reader, "RegistreringNummer"),
        RegistreringNummerRettighedGyldigFra = GetNullableString(reader, "RegistreringNummerRettighedGyldigFra"),
        RegistreringNummerRettighedGyldigTil = GetNullableString(reader, "RegistreringNummerRettighedGyldigTil"),
        RegistreringNummerUdloebDato = GetNullableString(reader, "RegistreringNummerUdloebDato"),
        OprettetUdFra = GetNullableString(reader, "OprettetUdFra"),
        Status = GetNullableString(reader, "Status"),
        StatusDato = GetNullableString(reader, "StatusDato"),
        FoersteRegistreringDato = GetNullableString(reader, "FoersteRegistreringDato"),
        StelNummer = GetNullableString(reader, "StelNummer"),
        StelNummerAnbringelse = GetNullableString(reader, "StelNummerAnbringelse"),
        TotalVaegt = GetNullableInt64(reader, "TotalVaegt"),
        EgenVaegt = GetNullableInt64(reader, "EgenVaegt"),
        TekniskTotalVaegt = GetNullableInt64(reader, "TekniskTotalVaegt"),
        AkselAntal = GetNullableInt64(reader, "AkselAntal"),
        AkselAfstand = GetNullableString(reader, "AkselAfstand"),
        StoersteAkselTryk = GetNullableInt64(reader, "StoersteAkselTryk"),
        TilkoblingMulighed = GetNullableInt64(reader, "TilkoblingMulighed"),
        TilkoblingsvaegtUdenBremser = GetNullableInt64(reader, "TilkoblingsvaegtUdenBremser"),
        TilkoblingsvaegtMedBremser = GetNullableInt64(reader, "TilkoblingsvaegtMedBremser"),
        TypeAnmeldelseNummer = GetNullableString(reader, "TypeAnmeldelseNummer"),
        TypeGodkendelseNummer = GetNullableString(reader, "TypeGodkendelseNummer"),
        TypegodkendtKategori = GetNullableString(reader, "TypegodkendtKategori"),
        EUVariant = GetNullableString(reader, "EUVariant"),
        EUVersion = GetNullableString(reader, "EUVersion"),
        Kommentar = GetNullableString(reader, "Kommentar"),
        AntalDoere = GetNullableInt64(reader, "AntalDoere"),
        AntalGear = GetNullableInt64(reader, "AntalGear"),
        Trafikskade = GetNullableInt64(reader, "Trafikskade"),
        NCAPTest = GetNullableInt64(reader, "NCAPTest"),
        Koeretoejstand = GetNullableString(reader, "Koeretoejstand"),
        TraekkendeAksler = GetNullableString(reader, "TraekkendeAksler"),
        EgnetTilTaxi = GetNullableInt64(reader, "EgnetTilTaxi"),
        KoereklarVaegtMaksimum = GetNullableInt64(reader, "KoereklarVaegtMaksimum"),
        KoereklarVaegtMinimum = GetNullableInt64(reader, "KoereklarVaegtMinimum"),
        MaksimumHastighed = GetNullableInt64(reader, "MaksimumHastighed"),
        ModelAar = GetNullableInt64(reader, "ModelAar"),
        OevrigtUdstyr = GetNullableString(reader, "OevrigtUdstyr"),
        PaahaengVognTotalVaegt = GetNullableInt64(reader, "PaahaengVognTotalVaegt"),
        PassagerAntal = GetNullableInt64(reader, "PassagerAntal"),
        SaettevognTilladtAkselTryk = GetNullableInt64(reader, "SaettevognTilladtAkselTryk"),
        SiddepladserMaksimum = GetNullableInt64(reader, "SiddepladserMaksimum"),
        SiddepladserMinimum = GetNullableInt64(reader, "SiddepladserMinimum"),
        SkammelBelastning = GetNullableInt64(reader, "SkammelBelastning"),
        SkatteAkselAntal = GetNullableInt64(reader, "SkatteAkselAntal"),
        SkatteAkselTryk = GetNullableInt64(reader, "SkatteAkselTryk"),
        SporviddenBagest = GetNullableInt64(reader, "SporviddenBagest"),
        SporviddenForrest = GetNullableInt64(reader, "SporviddenForrest"),
        StaapladserMinimum = GetNullableInt64(reader, "StaapladserMinimum"),
        VVaerdiLuft = GetNullableDouble(reader, "VVaerdiLuft"),
        VVaerdiMekanisk = GetNullableDouble(reader, "VVaerdiMekanisk"),
        VeteranKoeretoejOriginal = GetNullableInt64(reader, "VeteranKoeretoejOriginal"),
        VogntogVaegt = GetNullableInt64(reader, "VogntogVaegt"),
        FaelgDaek = GetNullableString(reader, "FaelgDaek"),
        Fabrikant = GetNullableString(reader, "Fabrikant"),
        Er30PctVarevogn = GetNullableInt64(reader, "Er30PctVarevogn"),
        MaerkeNummer = GetNullableInt64(reader, "MaerkeNummer"),
        MaerkeNavn = GetNullableString(reader, "MaerkeNavn"),
        ModelNummer = GetNullableInt64(reader, "ModelNummer"),
        ModelNavn = GetNullableString(reader, "ModelNavn"),
        VariantNummer = GetNullableInt64(reader, "VariantNummer"),
        VariantNavn = GetNullableString(reader, "VariantNavn"),
        TypeNummer = GetNullableInt64(reader, "TypeNummer"),
        TypeNavn = GetNullableString(reader, "TypeNavn"),
        FarveNummer = GetNullableInt64(reader, "FarveNummer"),
        FarveNavn = GetNullableString(reader, "FarveNavn"),
        KarrosseriNavn = GetNullableString(reader, "KarrosseriNavn"),
        NormNummer = GetNullableInt64(reader, "NormNummer"),
        NormNavn = GetNullableString(reader, "NormNavn"),
        MiljoeEmissionCO = GetNullableDouble(reader, "MiljoeEmissionCO"),
        MiljoeEmissionHCPlusNOX = GetNullableDouble(reader, "MiljoeEmissionHCPlusNOX"),
        MiljoeEmissionNOX = GetNullableDouble(reader, "MiljoeEmissionNOX"),
        MiljoeNyttelastvaerdi = GetNullableDouble(reader, "MiljoeNyttelastvaerdi"),
        MiljoePartikelFilter = GetNullableInt64(reader, "MiljoePartikelFilter"),
        MiljoePartikler = GetNullableDouble(reader, "MiljoePartikler"),
        MiljoeRoegtaethed = GetNullableDouble(reader, "MiljoeRoegtaethed"),
        MiljoeRoegtaethedOmdrejningstal = GetNullableInt64(reader, "MiljoeRoegtaethedOmdrejningstal"),
        MiljoeTungtNulEmissionKoeretoej = GetNullableInt64(reader, "MiljoeTungtNulEmissionKoeretoej"),
        MotorCylinderAntal = GetNullableInt64(reader, "MotorCylinderAntal"),
        MotorSlagVolumen = GetNullableDouble(reader, "MotorSlagVolumen"),
        MotorSlagVolumenIkkeTilgaengelig = GetNullableInt64(reader, "MotorSlagVolumenIkkeTilgaengelig"),
        MotorStoersteEffekt = GetNullableDouble(reader, "MotorStoersteEffekt"),
        MotorStoersteEffektIkkeTilgaengelig = GetNullableInt64(reader, "MotorStoersteEffektIkkeTilgaengelig"),
        MotorKilometerstand = GetNullableInt64(reader, "MotorKilometerstand"),
        MotorKilometerstandDokumentation = GetNullableInt64(reader, "MotorKilometerstandDokumentation"),
        MotorKilometerstandIkkeTilgaengelig = GetNullableInt64(reader, "MotorKilometerstandIkkeTilgaengelig"),
        MotorInnovativTeknik = GetNullableInt64(reader, "MotorInnovativTeknik"),
        MotorInnovativTeknikAntal = GetNullableDouble(reader, "MotorInnovativTeknikAntal"),
        MotorKoerselStoej = GetNullableDouble(reader, "MotorKoerselStoej"),
        MotorStandStoej = GetNullableDouble(reader, "MotorStandStoej"),
        MotorStandStoejOmdrejningstal = GetNullableInt64(reader, "MotorStandStoejOmdrejningstal"),
        MotorBraendselscelle = GetNullableInt64(reader, "MotorBraendselscelle"),
        MotorMaerkning = GetNullableString(reader, "MotorMaerkning"),
        SynSynsType = GetNullableString(reader, "SynSynsType"),
        SynSynsDato = GetNullableString(reader, "SynSynsDato"),
        SynSynsResultat = GetNullableString(reader, "SynSynsResultat"),
        SynStatus = GetNullableString(reader, "SynStatus"),
        SynStatusDato = GetNullableString(reader, "SynStatusDato"),
        RegistreringStatus = GetNullableString(reader, "RegistreringStatus"),
        RegistreringStatusDato = GetNullableString(reader, "RegistreringStatusDato")
    };

    public static KoeretoejAnvendelseDto ToKoeretoejAnvendelseDto(this SqliteDataReader reader) => new()
    {
        AnvendelseNummer = GetNullableInt64(reader, "AnvendelseNummer"),
        AnvendelseNavn = GetNullableString(reader, "AnvendelseNavn")
    };

    public static KoeretoejSupplerendeKarrosseriDto ToKoeretoejSupplerendeKarrosseriDto(this SqliteDataReader reader) => new()
    {
        TypeNummer = GetNullableInt64(reader, "TypeNummer"),
        TypeNavn = GetNullableString(reader, "TypeNavn")
    };

    public static KoeretoejDrivmiddelDto ToKoeretoejDrivmiddelDto(this SqliteDataReader reader) => new()
    {
        DrivkraftTypeNummer = GetNullableInt64(reader, "DrivkraftTypeNummer"),
        DrivkraftTypeNavn = GetNullableString(reader, "DrivkraftTypeNavn"),
        KmPerLiter = GetNullableDouble(reader, "KmPerLiter"),
        CO2Udslip = GetNullableDouble(reader, "CO2Udslip"),
        ElektriskForbrug = GetNullableDouble(reader, "ElektriskForbrug"),
        MaaleNormNummer = GetNullableInt64(reader, "MaaleNormNummer"),
        MaaleNormNavn = GetNullableString(reader, "MaaleNormNavn"),
        ErPrimaer = GetNullableInt64(reader, "ErPrimaer")
    };

    public static KoeretoejUdstyrDto ToKoeretoejUdstyrDto(this SqliteDataReader reader) => new()
    {
        UdstyrTypeNummer = GetNullableInt64(reader, "UdstyrTypeNummer"),
        UdstyrTypeNavn = GetNullableString(reader, "UdstyrTypeNavn"),
        Antal = GetNullableInt64(reader, "Antal"),
        VisesVedSyn = GetNullableInt64(reader, "VisesVedSyn"),
        VisesVedForespoergsel = GetNullableInt64(reader, "VisesVedForespoergsel"),
        VisesVedStandardOprettelse = GetNullableInt64(reader, "VisesVedStandardOprettelse")
    };

    public static KoeretoejBlokeringAarsagDto ToKoeretoejBlokeringAarsagDto(this SqliteDataReader reader) => new()
    {
        TypeNummer = GetNullableInt64(reader, "TypeNummer"),
        TypeNavn = GetNullableString(reader, "TypeNavn")
    };

    public static KoeretoejTilladelseDto ToKoeretoejTilladelseDto(this SqliteDataReader reader) => new()
    {
        GyldigFra = GetNullableString(reader, "GyldigFra"),
        Kommentar = GetNullableString(reader, "Kommentar"),
        TypeNummer = GetNullableInt64(reader, "TypeNummer"),
        TypeNavn = GetNullableString(reader, "TypeNavn"),
        DetaljeReferenceKoeretoejIdent = GetNullableString(reader, "DetaljeReferenceKoeretoejIdent")
    };

    /// <summary>The Koeretoej columns <see cref="ToKoeretoejListItemDto"/> reads. A search selects exactly these.</summary>
    public const string ListItemColumns =
        "KoeretoejIdent, RegistreringNummer, StelNummer, KoeretoejArtNavn, MaerkeNavn, ModelNavn, VariantNavn, ModelAar, " +
        "FarveNavn, FoersteRegistreringDato, Status, StatusDato, RegistreringNummerUdloebDato";

    public static KoeretoejListItemDto ToKoeretoejListItemDto(this SqliteDataReader reader) => new()
    {
        KoeretoejIdent = GetNullableString(reader, "KoeretoejIdent") ?? string.Empty,
        RegistreringNummer = GetNullableString(reader, "RegistreringNummer"),
        StelNummer = GetNullableString(reader, "StelNummer"),
        KoeretoejArtNavn = GetNullableString(reader, "KoeretoejArtNavn"),
        MaerkeNavn = GetNullableString(reader, "MaerkeNavn"),
        ModelNavn = GetNullableString(reader, "ModelNavn"),
        VariantNavn = GetNullableString(reader, "VariantNavn"),
        ModelAar = GetNullableInt64(reader, "ModelAar"),
        FarveNavn = GetNullableString(reader, "FarveNavn"),
        FoersteRegistreringDato = GetNullableString(reader, "FoersteRegistreringDato"),
        Status = GetNullableString(reader, "Status"),
        StatusDato = GetNullableString(reader, "StatusDato"),
        RegistreringNummerUdloebDato = GetNullableString(reader, "RegistreringNummerUdloebDato")
    };

    private static string? GetNullableString(SqliteDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static long? GetNullableInt64(SqliteDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
    }

    private static double? GetNullableDouble(SqliteDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetDouble(ordinal);
    }
}
