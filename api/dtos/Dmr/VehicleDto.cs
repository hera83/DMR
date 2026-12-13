using System.ComponentModel;

namespace api.Dtos.Dmr;

[Description("Ét køretøj fra det nyeste DMR-datasæt, felt for felt som Motorstyrelsen eksporterer det. Værdierne er rå: tal er tal, flag er 0/1, og datoer er tekst som i eksporten. Felter uden værdi er null.")]
public class VehicleDto
{
    [Description("Motorstyrelsens faste id for køretøjet. Ændrer sig ikke, når nummerpladen skifter.")]
    public string KoeretoejIdent { get; set; } = string.Empty;

    [Description("Kode for køretøjets art.")]
    public long? KoeretoejArtNummer { get; set; }

    [Description("Køretøjets art, fx Personbil, Varebil eller Motorcykel.")]
    public string? KoeretoejArtNavn { get; set; }

    [Description("Kode for køretøjets primære anvendelse.")]
    public long? AnvendelseNummer { get; set; }

    [Description("Køretøjets primære anvendelse, fx Privat personkørsel. Den fulde liste står i anvendelser.")]
    public string? AnvendelseNavn { get; set; }

    [Description("Start på den nyeste leasingperiode. Dato som tekst fra eksporten (fx 2014-04-15+02:00). null, hvis køretøjet ikke er leaset.")]
    public string? LeasingGyldigFra { get; set; }

    [Description("Slut på den nyeste leasingperiode. Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? LeasingGyldigTil { get; set; }

    [Description("Registreringsnummeret (nummerpladen), fx AB12345.")]
    public string? RegistreringNummer { get; set; }

    [Description("Hvornår retten til registreringsnummeret begyndte. Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? RegistreringNummerRettighedGyldigFra { get; set; }

    [Description("Hvornår retten til registreringsnummeret ophører. Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? RegistreringNummerRettighedGyldigTil { get; set; }

    [Description("Hvornår registreringsnummeret udløber. Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? RegistreringNummerUdloebDato { get; set; }

    [Description("Hvad køretøjet er oprettet ud fra, fx Typeattest, CocDokument eller Registreringssyn.")]
    public string? OprettetUdFra { get; set; }

    [Description("Køretøjets status, fx Registreret, Afmeldt, Skrottet eller Eksporteret.")]
    public string? Status { get; set; }

    [Description("Hvornår status sidst ændrede sig. Tidspunkt som tekst fra eksporten (fx 2014-04-15T10:06:01.000+02:00).")]
    public string? StatusDato { get; set; }

    [Description("Første registrering (også i udlandet, hvis køretøjet er importeret). Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? FoersteRegistreringDato { get; set; }

    [Description("Stelnummer (VIN).")]
    public string? StelNummer { get; set; }

    [Description("Hvor stelnummeret sidder på køretøjet.")]
    public string? StelNummerAnbringelse { get; set; }

    [Description("Tilladt totalvægt i kg.")]
    public long? TotalVaegt { get; set; }

    [Description("Egenvægt i kg.")]
    public long? EgenVaegt { get; set; }

    [Description("Teknisk tilladt totalvægt i kg.")]
    public long? TekniskTotalVaegt { get; set; }

    [Description("Antal aksler.")]
    public long? AkselAntal { get; set; }

    [Description("Akselafstand i mm som tekst. Kan være flere værdier, når køretøjet har mere end to aksler.")]
    public string? AkselAfstand { get; set; }

    [Description("Største tilladte akseltryk i kg.")]
    public long? StoersteAkselTryk { get; set; }

    [Description("Om køretøjet må trække påhængskøretøj. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? TilkoblingMulighed { get; set; }

    [Description("Største tilladte vægt af påhængskøretøj uden bremser i kg.")]
    public long? TilkoblingsvaegtUdenBremser { get; set; }

    [Description("Største tilladte vægt af påhængskøretøj med bremser i kg.")]
    public long? TilkoblingsvaegtMedBremser { get; set; }

    [Description("Nummeret på typeanmeldelsen.")]
    public string? TypeAnmeldelseNummer { get; set; }

    [Description("Nummeret på EU-typegodkendelsen.")]
    public string? TypeGodkendelseNummer { get; set; }

    [Description("Typegodkendt køretøjskategori, fx M1 (personbil) eller N1 (varebil).")]
    public string? TypegodkendtKategori { get; set; }

    [Description("Variant i EU-typegodkendelsen.")]
    public string? EUVariant { get; set; }

    [Description("Version i EU-typegodkendelsen.")]
    public string? EUVersion { get; set; }

    [Description("Fri kommentar på køretøjet fra registeret.")]
    public string? Kommentar { get; set; }

    [Description("Antal døre.")]
    public long? AntalDoere { get; set; }

    [Description("Antal gear.")]
    public long? AntalGear { get; set; }

    [Description("Om køretøjet er registreret med en trafikskade. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? Trafikskade { get; set; }

    [Description("Om køretøjet er NCAP-testet. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? NCAPTest { get; set; }

    [Description("Køretøjets stand ved vurdering, fx Middel, UnderMiddel eller OverMiddel.")]
    public string? Koeretoejstand { get; set; }

    [Description("De trækkende aksler som tekst, fx 1 eller 1, 2.")]
    public string? TraekkendeAksler { get; set; }

    [Description("Om køretøjet er egnet til taxikørsel. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? EgnetTilTaxi { get; set; }

    [Description("Største køreklare vægt i kg.")]
    public long? KoereklarVaegtMaksimum { get; set; }

    [Description("Mindste køreklare vægt i kg.")]
    public long? KoereklarVaegtMinimum { get; set; }

    [Description("Konstruktivt bestemt maksimal hastighed i km/t.")]
    public long? MaksimumHastighed { get; set; }

    [Description("Modelår.")]
    public long? ModelAar { get; set; }

    [Description("Andet udstyr som fri tekst.")]
    public string? OevrigtUdstyr { get; set; }

    [Description("Største tilladte totalvægt af påhængsvogn i kg.")]
    public long? PaahaengVognTotalVaegt { get; set; }

    [Description("Antal passagerer.")]
    public long? PassagerAntal { get; set; }

    [Description("Tilladt akseltryk for sættevogn i kg.")]
    public long? SaettevognTilladtAkselTryk { get; set; }

    [Description("Største antal siddepladser.")]
    public long? SiddepladserMaksimum { get; set; }

    [Description("Mindste antal siddepladser.")]
    public long? SiddepladserMinimum { get; set; }

    [Description("Tilladt skammelbelastning i kg.")]
    public long? SkammelBelastning { get; set; }

    [Description("Antal skatteaksler.")]
    public long? SkatteAkselAntal { get; set; }

    [Description("Skatteakseltryk i kg.")]
    public long? SkatteAkselTryk { get; set; }

    [Description("Sporvidde bagest i mm.")]
    public long? SporviddenBagest { get; set; }

    [Description("Sporvidde forrest i mm.")]
    public long? SporviddenForrest { get; set; }

    [Description("Mindste antal ståpladser.")]
    public long? StaapladserMinimum { get; set; }

    [Description("V-værdi for luftaffjedring.")]
    public double? VVaerdiLuft { get; set; }

    [Description("V-værdi for mekanisk affjedring.")]
    public double? VVaerdiMekanisk { get; set; }

    [Description("Om køretøjet er et originalt veterankøretøj. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? VeteranKoeretoejOriginal { get; set; }

    [Description("Største tilladte vogntogsvægt i kg.")]
    public long? VogntogVaegt { get; set; }

    [Description("Fælge og dæk pr. aksel som fri tekst.")]
    public string? FaelgDaek { get; set; }

    [Description("Fabrikantens navn.")]
    public string? Fabrikant { get; set; }

    [Description("Om varebilen er registreret som 30 %-varevogn. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? Er30PctVarevogn { get; set; }

    [Description("Kode for mærket.")]
    public long? MaerkeNummer { get; set; }

    [Description("Mærket, fx Volkswagen.")]
    public string? MaerkeNavn { get; set; }

    [Description("Kode for modellen.")]
    public long? ModelNummer { get; set; }

    [Description("Modellen, fx Golf.")]
    public string? ModelNavn { get; set; }

    [Description("Kode for varianten.")]
    public long? VariantNummer { get; set; }

    [Description("Varianten, fx 1,4 TSI.")]
    public string? VariantNavn { get; set; }

    [Description("Kode for typen.")]
    public long? TypeNummer { get; set; }

    [Description("Typen.")]
    public string? TypeNavn { get; set; }

    [Description("Kode for farven.")]
    public long? FarveNummer { get; set; }

    [Description("Farven, fx Sort.")]
    public string? FarveNavn { get; set; }

    [Description("Karrosseritypen, fx Hatchback eller Stationcar.")]
    public string? KarrosseriNavn { get; set; }

    [Description("Kode for den miljønorm, køretøjet er godkendt efter.")]
    public long? NormNummer { get; set; }

    [Description("Miljønormen, fx Euro 6.")]
    public string? NormNavn { get; set; }

    [Description("Udledning af kulilte (CO) i g/km.")]
    public double? MiljoeEmissionCO { get; set; }

    [Description("Udledning af kulbrinter og kvælstofoxider (HC + NOx) i g/km.")]
    public double? MiljoeEmissionHCPlusNOX { get; set; }

    [Description("Udledning af kvælstofoxider (NOx) i g/km.")]
    public double? MiljoeEmissionNOX { get; set; }

    [Description("Nyttelastværdi.")]
    public double? MiljoeNyttelastvaerdi { get; set; }

    [Description("Om køretøjet har partikelfilter. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MiljoePartikelFilter { get; set; }

    [Description("Udledning af partikler i g/km.")]
    public double? MiljoePartikler { get; set; }

    [Description("Røgtæthed (dieselmotorer).")]
    public double? MiljoeRoegtaethed { get; set; }

    [Description("Omdrejningstal ved måling af røgtæthed.")]
    public long? MiljoeRoegtaethedOmdrejningstal { get; set; }

    [Description("Om køretøjet er et tungt nulemissionskøretøj. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MiljoeTungtNulEmissionKoeretoej { get; set; }

    [Description("Antal cylindre.")]
    public long? MotorCylinderAntal { get; set; }

    [Description("Slagvolumen i cm³.")]
    public double? MotorSlagVolumen { get; set; }

    [Description("Om slagvolumen ikke er oplyst. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MotorSlagVolumenIkkeTilgaengelig { get; set; }

    [Description("Største effekt i kW.")]
    public double? MotorStoersteEffekt { get; set; }

    [Description("Om største effekt ikke er oplyst. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MotorStoersteEffektIkkeTilgaengelig { get; set; }

    [Description("Seneste registrerede kilometerstand.")]
    public long? MotorKilometerstand { get; set; }

    [Description("Om kilometerstanden er dokumenteret. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MotorKilometerstandDokumentation { get; set; }

    [Description("Om kilometerstanden ikke er oplyst. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MotorKilometerstandIkkeTilgaengelig { get; set; }

    [Description("Om køretøjet har innovativ teknik (EU-økoinnovation), der sparer CO2. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MotorInnovativTeknik { get; set; }

    [Description("CO2-besparelsen i g/km fra den innovative teknik. Et decimaltal, selv om navnet siger antal.")]
    public double? MotorInnovativTeknikAntal { get; set; }

    [Description("Kørselsstøj i dB(A).")]
    public double? MotorKoerselStoej { get; set; }

    [Description("Standstøj i dB(A).")]
    public double? MotorStandStoej { get; set; }

    [Description("Omdrejningstal ved måling af standstøj.")]
    public long? MotorStandStoejOmdrejningstal { get; set; }

    [Description("Om motoren har brændselscelle. Flag fra eksporten: 1 = ja, 0 = nej, null = ikke oplyst.")]
    public long? MotorBraendselscelle { get; set; }

    [Description("Motorens mærkning (motorkode).")]
    public string? MotorMaerkning { get; set; }

    [Description("Typen af det seneste syn, fx PeriodiskSyn eller Registreringssyn.")]
    public string? SynSynsType { get; set; }

    [Description("Dato for det seneste syn. Dato som tekst fra eksporten (fx 2014-04-15+02:00).")]
    public string? SynSynsDato { get; set; }

    [Description("Resultatet af det seneste syn, fx Godkendt eller IkkeGodkendt.")]
    public string? SynSynsResultat { get; set; }

    [Description("Status for synet, fx Aktiv.")]
    public string? SynStatus { get; set; }

    [Description("Hvornår synets status sidst ændrede sig. Tidspunkt som tekst fra eksporten (fx 2014-04-15T10:06:01.000+02:00).")]
    public string? SynStatusDato { get; set; }

    [Description("Registreringens status, fx Registreret, Afmeldt eller UnderUdarbejdelse.")]
    public string? RegistreringStatus { get; set; }

    [Description("Hvornår registreringens status sidst ændrede sig. Tidspunkt som tekst fra eksporten (fx 2014-04-15T10:06:01.000+02:00).")]
    public string? RegistreringStatusDato { get; set; }

    [Description("Hele listen over anvendelser. Er kun udfyldt for køretøjer med flere anvendelser. Den primære står i anvendelseNummer og anvendelseNavn.")]
    public List<VehicleAnvendelseDto> Anvendelser { get; set; } = [];

    [Description("Supplerende karrosserityper.")]
    public List<VehicleSupplerendeKarrosseriDto> SupplerendeKarrosserier { get; set; } = [];

    [Description("Drivmidler og forbrug. To rækker for en hybrid.")]
    public List<VehicleDrivmiddelDto> Drivmidler { get; set; } = [];

    [Description("Registreret udstyr.")]
    public List<VehicleUdstyrDto> Udstyr { get; set; } = [];

    [Description("Årsager til, at køretøjet er blokeret. Tom, hvis det ikke er blokeret.")]
    public List<VehicleBlokeringAarsagDto> BlokeringAarsager { get; set; } = [];

    [Description("Tilladelser på køretøjet, fx til et koblet påhængskøretøj.")]
    public List<VehicleTilladelseDto> Tilladelser { get; set; } = [];
}
