using api.Repositories.DmrDatasets.Dtos;

namespace api.Dtos.Dmr;

public static class DmrMapper
{
    public static GetVehicleDmrResponseDto ToGetVehicleDmrResponseDto(this VehicleLookupDto lookup) => new()
    {
        DatasetSourceFileName = lookup.Dataset.SourceFileName,
        DatasetSourceFileModifiedAt = lookup.Dataset.SourceFileModifiedAt,
        DatasetCreatedAt = lookup.Dataset.CreatedAt,
        Vehicle = lookup.Koeretoej.ToVehicleDto()
    };

    public static GetByIdDmrResponseDto ToGetByIdDmrResponseDto(this VehicleLookupDto lookup) => new()
    {
        DatasetSourceFileName = lookup.Dataset.SourceFileName,
        DatasetSourceFileModifiedAt = lookup.Dataset.SourceFileModifiedAt,
        DatasetCreatedAt = lookup.Dataset.CreatedAt,
        Vehicle = lookup.Koeretoej.ToVehicleDto()
    };

    public static SearchKoeretoejerDto ToSearchKoeretoejerDto(this GetAllDmrRequestDto request) => new()
    {
        RegistreringNummer = request.RegistreringNummer,
        StelNummer = request.StelNummer,
        MaerkeNavn = request.MaerkeNavn,
        ModelNavn = request.ModelNavn,
        Status = request.Status,
        KoeretoejArtNavn = request.KoeretoejArtNavn,
        ModelAarFra = request.ModelAarFra,
        ModelAarTil = request.ModelAarTil,
        Page = request.Page,
        PageSize = request.PageSize
    };

    public static GetAllDmrResponseDto ToGetAllDmrResponseDto(this KoeretoejSearchResultDto result) => new()
    {
        DatasetSourceFileName = result.Dataset.SourceFileName,
        DatasetSourceFileModifiedAt = result.Dataset.SourceFileModifiedAt,
        DatasetCreatedAt = result.Dataset.CreatedAt,
        Items = result.Items.Select(x => x.ToVehicleListItemDto()).ToList(),
        TotalCount = result.TotalCount,
        Page = result.Page,
        PageSize = result.PageSize
    };

    public static VehicleListItemDto ToVehicleListItemDto(this KoeretoejListItemDto source) => new()
    {
        KoeretoejIdent = source.KoeretoejIdent,
        RegistreringNummer = source.RegistreringNummer,
        StelNummer = source.StelNummer,
        KoeretoejArtNavn = source.KoeretoejArtNavn,
        MaerkeNavn = source.MaerkeNavn,
        ModelNavn = source.ModelNavn,
        VariantNavn = source.VariantNavn,
        ModelAar = source.ModelAar,
        FarveNavn = source.FarveNavn,
        FoersteRegistreringDato = source.FoersteRegistreringDato,
        Status = source.Status,
        StatusDato = source.StatusDato,
        RegistreringNummerUdloebDato = source.RegistreringNummerUdloebDato
    };

    public static SearchMaerkerDto ToSearchMaerkerDto(this GetMaerkerDmrRequestDto request) => new()
    {
        MaerkeNavn = request.MaerkeNavn,
        Page = request.Page,
        PageSize = request.PageSize
    };

    public static GetMaerkerDmrResponseDto ToGetMaerkerDmrResponseDto(this MaerkeSearchResultDto result) => new()
    {
        DatasetSourceFileName = result.Dataset.SourceFileName,
        DatasetSourceFileModifiedAt = result.Dataset.SourceFileModifiedAt,
        DatasetCreatedAt = result.Dataset.CreatedAt,
        Items = result.Items.Select(x => x.ToMaerkeItemDto()).ToList(),
        TotalCount = result.TotalCount,
        Page = result.Page,
        PageSize = result.PageSize
    };

    public static MaerkeItemDto ToMaerkeItemDto(this MaerkeDto source) => new()
    {
        MaerkeNavn = source.MaerkeNavn,
        VehicleCount = source.VehicleCount,
        RegisteredCount = source.RegisteredCount
    };

    public static VehicleDto ToVehicleDto(this KoeretoejDto source) => new()
    {
        KoeretoejIdent = source.KoeretoejIdent,
        KoeretoejArtNummer = source.KoeretoejArtNummer,
        KoeretoejArtNavn = source.KoeretoejArtNavn,
        AnvendelseNummer = source.AnvendelseNummer,
        AnvendelseNavn = source.AnvendelseNavn,
        LeasingGyldigFra = source.LeasingGyldigFra,
        LeasingGyldigTil = source.LeasingGyldigTil,
        RegistreringNummer = source.RegistreringNummer,
        RegistreringNummerRettighedGyldigFra = source.RegistreringNummerRettighedGyldigFra,
        RegistreringNummerRettighedGyldigTil = source.RegistreringNummerRettighedGyldigTil,
        RegistreringNummerUdloebDato = source.RegistreringNummerUdloebDato,
        OprettetUdFra = source.OprettetUdFra,
        Status = source.Status,
        StatusDato = source.StatusDato,
        FoersteRegistreringDato = source.FoersteRegistreringDato,
        StelNummer = source.StelNummer,
        StelNummerAnbringelse = source.StelNummerAnbringelse,
        TotalVaegt = source.TotalVaegt,
        EgenVaegt = source.EgenVaegt,
        TekniskTotalVaegt = source.TekniskTotalVaegt,
        AkselAntal = source.AkselAntal,
        AkselAfstand = source.AkselAfstand,
        StoersteAkselTryk = source.StoersteAkselTryk,
        TilkoblingMulighed = source.TilkoblingMulighed,
        TilkoblingsvaegtUdenBremser = source.TilkoblingsvaegtUdenBremser,
        TilkoblingsvaegtMedBremser = source.TilkoblingsvaegtMedBremser,
        TypeAnmeldelseNummer = source.TypeAnmeldelseNummer,
        TypeGodkendelseNummer = source.TypeGodkendelseNummer,
        TypegodkendtKategori = source.TypegodkendtKategori,
        EUVariant = source.EUVariant,
        EUVersion = source.EUVersion,
        Kommentar = source.Kommentar,
        AntalDoere = source.AntalDoere,
        AntalGear = source.AntalGear,
        Trafikskade = source.Trafikskade,
        NCAPTest = source.NCAPTest,
        Koeretoejstand = source.Koeretoejstand,
        TraekkendeAksler = source.TraekkendeAksler,
        EgnetTilTaxi = source.EgnetTilTaxi,
        KoereklarVaegtMaksimum = source.KoereklarVaegtMaksimum,
        KoereklarVaegtMinimum = source.KoereklarVaegtMinimum,
        MaksimumHastighed = source.MaksimumHastighed,
        ModelAar = source.ModelAar,
        OevrigtUdstyr = source.OevrigtUdstyr,
        PaahaengVognTotalVaegt = source.PaahaengVognTotalVaegt,
        PassagerAntal = source.PassagerAntal,
        SaettevognTilladtAkselTryk = source.SaettevognTilladtAkselTryk,
        SiddepladserMaksimum = source.SiddepladserMaksimum,
        SiddepladserMinimum = source.SiddepladserMinimum,
        SkammelBelastning = source.SkammelBelastning,
        SkatteAkselAntal = source.SkatteAkselAntal,
        SkatteAkselTryk = source.SkatteAkselTryk,
        SporviddenBagest = source.SporviddenBagest,
        SporviddenForrest = source.SporviddenForrest,
        StaapladserMinimum = source.StaapladserMinimum,
        VVaerdiLuft = source.VVaerdiLuft,
        VVaerdiMekanisk = source.VVaerdiMekanisk,
        VeteranKoeretoejOriginal = source.VeteranKoeretoejOriginal,
        VogntogVaegt = source.VogntogVaegt,
        FaelgDaek = source.FaelgDaek,
        Fabrikant = source.Fabrikant,
        Er30PctVarevogn = source.Er30PctVarevogn,
        MaerkeNummer = source.MaerkeNummer,
        MaerkeNavn = source.MaerkeNavn,
        ModelNummer = source.ModelNummer,
        ModelNavn = source.ModelNavn,
        VariantNummer = source.VariantNummer,
        VariantNavn = source.VariantNavn,
        TypeNummer = source.TypeNummer,
        TypeNavn = source.TypeNavn,
        FarveNummer = source.FarveNummer,
        FarveNavn = source.FarveNavn,
        KarrosseriNavn = source.KarrosseriNavn,
        NormNummer = source.NormNummer,
        NormNavn = source.NormNavn,
        MiljoeEmissionCO = source.MiljoeEmissionCO,
        MiljoeEmissionHCPlusNOX = source.MiljoeEmissionHCPlusNOX,
        MiljoeEmissionNOX = source.MiljoeEmissionNOX,
        MiljoeNyttelastvaerdi = source.MiljoeNyttelastvaerdi,
        MiljoePartikelFilter = source.MiljoePartikelFilter,
        MiljoePartikler = source.MiljoePartikler,
        MiljoeRoegtaethed = source.MiljoeRoegtaethed,
        MiljoeRoegtaethedOmdrejningstal = source.MiljoeRoegtaethedOmdrejningstal,
        MiljoeTungtNulEmissionKoeretoej = source.MiljoeTungtNulEmissionKoeretoej,
        MotorCylinderAntal = source.MotorCylinderAntal,
        MotorSlagVolumen = source.MotorSlagVolumen,
        MotorSlagVolumenIkkeTilgaengelig = source.MotorSlagVolumenIkkeTilgaengelig,
        MotorStoersteEffekt = source.MotorStoersteEffekt,
        MotorStoersteEffektIkkeTilgaengelig = source.MotorStoersteEffektIkkeTilgaengelig,
        MotorKilometerstand = source.MotorKilometerstand,
        MotorKilometerstandDokumentation = source.MotorKilometerstandDokumentation,
        MotorKilometerstandIkkeTilgaengelig = source.MotorKilometerstandIkkeTilgaengelig,
        MotorInnovativTeknik = source.MotorInnovativTeknik,
        MotorInnovativTeknikAntal = source.MotorInnovativTeknikAntal,
        MotorKoerselStoej = source.MotorKoerselStoej,
        MotorStandStoej = source.MotorStandStoej,
        MotorStandStoejOmdrejningstal = source.MotorStandStoejOmdrejningstal,
        MotorBraendselscelle = source.MotorBraendselscelle,
        MotorMaerkning = source.MotorMaerkning,
        SynSynsType = source.SynSynsType,
        SynSynsDato = source.SynSynsDato,
        SynSynsResultat = source.SynSynsResultat,
        SynStatus = source.SynStatus,
        SynStatusDato = source.SynStatusDato,
        RegistreringStatus = source.RegistreringStatus,
        RegistreringStatusDato = source.RegistreringStatusDato,
        Anvendelser = source.Anvendelser.Select(x => x.ToVehicleAnvendelseDto()).ToList(),
        SupplerendeKarrosserier = source.SupplerendeKarrosserier.Select(x => x.ToVehicleSupplerendeKarrosseriDto()).ToList(),
        Drivmidler = source.Drivmidler.Select(x => x.ToVehicleDrivmiddelDto()).ToList(),
        Udstyr = source.Udstyr.Select(x => x.ToVehicleUdstyrDto()).ToList(),
        BlokeringAarsager = source.BlokeringAarsager.Select(x => x.ToVehicleBlokeringAarsagDto()).ToList(),
        Tilladelser = source.Tilladelser.Select(x => x.ToVehicleTilladelseDto()).ToList()
    };

    public static VehicleAnvendelseDto ToVehicleAnvendelseDto(this KoeretoejAnvendelseDto source) => new()
    {
        AnvendelseNummer = source.AnvendelseNummer,
        AnvendelseNavn = source.AnvendelseNavn
    };

    public static VehicleSupplerendeKarrosseriDto ToVehicleSupplerendeKarrosseriDto(this KoeretoejSupplerendeKarrosseriDto source) => new()
    {
        TypeNummer = source.TypeNummer,
        TypeNavn = source.TypeNavn
    };

    public static VehicleDrivmiddelDto ToVehicleDrivmiddelDto(this KoeretoejDrivmiddelDto source) => new()
    {
        DrivkraftTypeNummer = source.DrivkraftTypeNummer,
        DrivkraftTypeNavn = source.DrivkraftTypeNavn,
        KmPerLiter = source.KmPerLiter,
        CO2Udslip = source.CO2Udslip,
        ElektriskForbrug = source.ElektriskForbrug,
        MaaleNormNummer = source.MaaleNormNummer,
        MaaleNormNavn = source.MaaleNormNavn,
        ErPrimaer = source.ErPrimaer
    };

    public static VehicleUdstyrDto ToVehicleUdstyrDto(this KoeretoejUdstyrDto source) => new()
    {
        UdstyrTypeNummer = source.UdstyrTypeNummer,
        UdstyrTypeNavn = source.UdstyrTypeNavn,
        Antal = source.Antal,
        VisesVedSyn = source.VisesVedSyn,
        VisesVedForespoergsel = source.VisesVedForespoergsel,
        VisesVedStandardOprettelse = source.VisesVedStandardOprettelse
    };

    public static VehicleBlokeringAarsagDto ToVehicleBlokeringAarsagDto(this KoeretoejBlokeringAarsagDto source) => new()
    {
        TypeNummer = source.TypeNummer,
        TypeNavn = source.TypeNavn
    };

    public static VehicleTilladelseDto ToVehicleTilladelseDto(this KoeretoejTilladelseDto source) => new()
    {
        GyldigFra = source.GyldigFra,
        Kommentar = source.Kommentar,
        TypeNummer = source.TypeNummer,
        TypeNavn = source.TypeNavn,
        DetaljeReferenceKoeretoejIdent = source.DetaljeReferenceKoeretoejIdent
    };
}
