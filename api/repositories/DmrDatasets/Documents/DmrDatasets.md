# DmrDatasets (repository)

**Formål:** Konverterer Motorstyrelsens DMR-eksport (`ESStatistikListeModtag`, en zip med én XML-fil på ~120 GB) til en SQLite-fil pr. datasæt, holder styr på datasættene og slår køretøjer op i det nyeste.
**Brug det når:** opgaven handler om de indlæste DMR-data: import, oprydning af gamle datasæt, opslag af køretøjer eller søgning efter køretøjer.
**Brug det ikke til:** at hente eksporten fra FTP (det er `services/Ftp`) eller at styre selve indlæsningsforløbet (det er `managers/DmrIngest`).
**Tabeller/filer:**
- Tabellen `DmrDatasets` i `app.db` (én række pr. datasæt)
- Datasæt-filerne `app_dbs/dmr_<yyyy-MM-dd>.db`, én pr. række i `DmrDatasets`. Filer bygget af ældre versioner er i WAL-tilstand og kan have `-wal`/`-shm` ved siden af.
- Under import: `app_dbs/dmr_<yyyy-MM-dd>.db.building`, som omdøbes ved succes og slettes ved fejl
- Eksport-zip'en i `app_files/FtpDownloads/` (skrevet af `FtpService`), som `ImportAsync` sletter efter succes, eller hvis den er beskadiget

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetLatestAsync()` | Det nyeste datasæt (efter `CreatedAt`), eller `null` hvis intet er indlæst. "Det aktuelle datasæt" betyder altid dette. |
| `ImportAsync(ImportDmrDatasetDto dto)` | Streamer XML'en direkte ud af zip'en ind i en ny datasæt-fil, flytter den på plads, registrerer rækken og sletter zip'en. Tager ~30-40 min på den fulde eksport (2-kerne laptop), så den må aldrig awaites i et HTTP-request. Returnerer datasættet + antal køretøjer, dublet-poster og sprungne poster. |
| `EnsureIndexesAsync()` | Tilføjer søgeindekset (`IX_Koeretoej_Maerke`) og mærkeoversigten (`MaerkeOversigt`) til det nyeste datasæt, hvis filen er bygget, før de fandtes. Skifter filen til WAL, mens de bygges, så opslag kører videre, og tilbage til rollback-journal bagefter. Mærkeoversigten oprettes og fyldes i én transaktion, så den aldrig ses tom. `true`, hvis noget blev bygget. Ellers en hurtig no-op (to opslag i `sqlite_master`). Kaldes kun af `DmrIngestManager` (fra `DmrWorker`), aldrig fra et request: målt 1 min. 37 s for indekset og 13 s for mærkeoversigten på `dmr_2026-10-11.db`. |
| `PruneAsync(int keep)` | Beholder de `keep` nyeste datasæt og sletter resten: både række og fil. Returnerer antal slettede. |
| `GetVehicleByKoeretoejIdentAsync(string koeretoejIdent)` | Henter ét køretøj på primærnøglen i det nyeste datasæt, inkl. underlister. `null` hvis intet datasæt findes, eller id'et ikke findes. Ét opslag i primærnøglens indeks + seks små forespørgsler. |
| `SearchVehiclesAsync(SearchKoeretoejerDto search)` | Søger i det nyeste datasæt med filtre (AND) og paging (`PageSize` 1-100) og returnerer én side `KoeretoejListItemDto` (de kolonner, der skiller køretøjer ad) + `TotalCount`. Mindst ét af `RegistreringNummer`, `StelNummer` og `MaerkeNavn` skal være sat, ellers `ArgumentException` (kalderen validerer først). `null` hvis intet datasæt findes. Se Søgning. |
| `GetMaerkerAsync(SearchMaerkerDto search)` | Mærkeoversigten for det nyeste datasæt: én `MaerkeDto` pr. mærke (navn, antal i alt, antal med status Registreret), flest registrerede først, derefter flest i alt og navn. Valgfrit præfiks på navnet (som mærkefilteret i `SearchVehiclesAsync`) og paging (`PageSize` 1-500). `null` hvis intet datasæt findes. Læser tabellen `MaerkeOversigt` (~6.000 rækker, 0,01-0,04 s). Mangler den, beregnes den i forespørgslen (~10-14 s). Se Mærkeoversigten. |
| `GetVehicleByRegistreringNummerAsync(string registreringNummer)` | Slår et køretøj op (case-insensitivt) i det nyeste datasæt, inkl. underlister. Har nummeret siddet på flere køretøjer, vælges det aktive (se Samme nummer på flere køretøjer). `null` hvis intet datasæt findes, eller nummeret ikke findes. Hurtig: ét indekseret opslag + seks små forespørgsler. |

## Filer
- `DmrDatasetRepository.cs`: tabellen, stier, `ImportAsync` og oprydning. `DmrDatasetRepository.Import.cs`: XML→SQLite. `DmrDatasetRepository.Indexes.cs`: `EnsureIndexesAsync`. `DmrDatasetRepository.Vehicles.cs`: opslag. Begge opslag går gennem `LookupVehicleAsync`, som åbner det nyeste datasæt (`OpenDatasetForReadAsync`) og læser de seks underlister. `DmrDatasetRepository.Search.cs`: `SearchVehiclesAsync`. `DmrDatasetRepository.Maerker.cs`: `GetMaerkerAsync`.
- `DmrDatasetSchema.cs`: kolonnelisterne, der styrer både `CREATE TABLE` og `INSERT`, så de aldrig kan drive fra hinanden, samt tabeller og indekser.
- `VehicleBatchWriter.cs`: skriver køretøjerne, afgør dubletter og samler mange køretøjer pr. transaktion.
- `PreparedInsert.cs`: én forberedt `INSERT` på SQLite-handlet med værdier bundet efter position.
- `Crc32VerifyingStream.cs`: tjekker zip-entry'ens CRC-32 og længde, når XML'en er læst til ende.
- `Mappers/KoeretoejMapper.cs`: `SqliteDataReader` → `Koeretoej*Dto`. `Mappers/MaerkeMapper.cs`: `SqliteDataReader` → `MaerkeDto`. `Mappers/DmrDatasetMapper.cs`: EF-mapper til `DmrDatasets`.
- `Dtos/Xml/`: ~40 klasser, der spejler eksportens XML 1:1 til `XmlSerializer`. Alle bruger namespacet i `DmrXmlNamespace.Value`.

## Datasæt-filen
- Navnet dateres efter **XML-entry'ens egen last-write-tid** i zip'en, ikke importdagen. En sen eller gentaget import får derfor samme navn som de data, den indeholder.
- Filen bygges altid fra bunden under navnet `<fil>.building` og flyttes på plads, når den er færdig. Det aktuelle datasæt svarer derfor på opslag under hele importen, også når samme dags fil genopbygges, og en halvfærdig fil har aldrig et datasæts navn. Peger en ældre række på samme filnavn, så erstattes den i samme `SaveChanges` som den nye række (unikt indeks på `DatabaseFileName` som sikkerhedsnet).
- Tabeller: `Koeretoej` (én række pr. køretøj, `KoeretoejIdent` er primærnøgle) + børnetabellerne `KoeretoejAnvendelse`, `KoeretoejSupplerendeKarrosseri`, `KoeretoejDrivmiddel`, `KoeretoejUdstyr`, `KoeretoejBlokeringAarsag` og `KoeretoejTilladelse`. Desuden den afledte `MaerkeOversigt` (se Mærkeoversigten).
- Børnetabellerne har en intern kolonne `KoeretoejRowId` (forælderens rowid), som kun importen bruger. Opslag vælger den ikke, så filer fra før den fandtes læses på samme måde.
- Nye filer er i rollback-journal-tilstand (ikke WAL). Efter importen skrives de kun af `EnsureIndexesAsync`, når en fil fra før søgeindekset eller mærkeoversigten mangler dem. Den skifter til WAL under byggeriet og tilbage bagefter, så læsere normalt ingen `-wal`/`-shm` ser.

### Indekser
| Indeks | Kolonner | Bruges af |
|---|---|---|
| Primærnøglen | `KoeretoejIdent` | Opslag på id og dubletter under importen |
| `IX_Koeretoej_RegistreringNummer` | `RegistreringNummer` (NOCASE fra kolonnen) | Opslag og søgning på nummerplade |
| `IX_Koeretoej_StelNummer` | `StelNummer` | Søgning på stelnummer (`SearchVehiclesAsync`) |
| `IX_Koeretoej_Maerke` (søgeindekset) | `MaerkeNavn COLLATE NOCASE, ModelNavn COLLATE NOCASE, Status, KoeretoejArtNavn, ModelAar` | Søgning på mærke med filtre på model, status, art og modelår |
| `IX_<børnetabel>_KoeretoejIdent` | `KoeretoejIdent` | Underlisterne ved opslag |

Alle indekser bygges efter indlæsningen i ét sorteret gennemløb (`DmrDatasetSchema.CreateIndexes`). Søgeindekset har `IF NOT EXISTS`, så `EnsureIndexesAsync` kan tilføje det til ældre filer.

Målt 2026-12-13 på 12.983.570 køretøjer: uden søgeindekset læser ethvert filter på mærke hele tabellen (27-36 s). Med det bruger et præfiks på `MaerkeNavn` (både `LIKE 'x%'` og et NOCASE-interval) indekset som covering index: `COUNT(*)` for VW (1,4 mio. rækker) 0,3 s, VW + `Status` 0,3 s, VW Golf + art + modelår 0,4 s, præfikset "v" (2,4 mio.) 0,4-0,7 s, en side med 25 ved forskydning 500.000 0,1 s. Indekset fylder ca. 586 MB. En gruppering pr. mærke over hele indekset tager 6,5 s (5.974 mærker uden forskel på store og små bogstaver).

### Kardinalitet (målt på et udsnit med 6.258 køretøjer)
| Struktur | Maks. pr. køretøj | Modelleret som |
|---|---|---|
| Farve, Syn | 1 | kolonner på `Koeretoej` |
| Anvendelse | 1 primær + evt. fuld liste | primær på `Koeretoej`, listen i `KoeretoejAnvendelse` |
| Drivmiddel | 2 (hybrid) | børnetabel |
| Tilladelse | 4 | børnetabel |
| SupplerendeKarrosseri | 4 | børnetabel |
| Udstyr | 26 | børnetabel |
| BlokeringAarsag | 1 i alle udsnit | børnetabel alligevel (se Kendte huller) |

## Dubletter (leasingperioder)
- **`KoeretoejIdent` er ikke unik i eksporten.** Et leaset køretøj har én `<Statistik>` pr. leasingperiode, i vilkårlig rækkefølge. Eksporten fra 2026-09-06 havde 14.044.826 poster for 12.930.288 køretøjer, altså 1.114.538 ekstra poster (7,9 %). I et udsnit på 112.128 poster var alle dubletter leasede køretøjer; de var ens på nær leasingperioden og enkelte underlister, og den sidste i filen var den nyeste periode i 146 af 298 tilfælde.
- **Posten med den seneste `LeasingGyldigFra` beholdes.** En manglende eller ulæselig dato tæller som ældst. Ved samme dato vinder den senere post i filen.
- `VehicleBatchWriter.Add` finder dubletten via primærnøglen, sletter den tabende `Koeretoej`-række med det samme og husker dens rowid. `Finish` sletter derefter alle tabende børnerækker i én omgang via `KoeretoejRowId`.
- Rowid sættes eksplicit og stiger altid. Ellers ville SQLite genbruge en netop slettet højeste rowid, og en dublet lige efter den post, den erstatter, ville miste sine egne børnerækker.

## Søgning (`SearchVehiclesAsync`)
- **Kun indekserede ankre.** Hver søgning starter i et indeks: `RegistreringNummer` (præcis, NOCASE), `StelNummer` (præcis, `IN (værdi, VÆRDI)`, fordi indekset skelner mellem store og små bogstaver, og kun ét stelnummer i 13 mio. har små bogstaver) eller `MaerkeNavn` (præfiks med `LIKE 'x%' ESCAPE '\'`, som SQLite gør til et interval i søgeindekset). `ModelNavn` (indeholder), `Status`, `KoeretoejArtNavn` (præcis, NOCASE) og `ModelAar` (interval) indsnævrer kun. De ligger alle i søgeindekset, så med et mærke tjekkes de på indeksposterne uden opslag i tabellen.
- **Rækkefølge:** med nummer eller stelnummer `ActiveFirstOrderBy` (samme regel som `GetVehicleByRegistreringNummerAsync`) og derefter `KoeretoejIdent`. Med mærke alene præcis søgeindeksets kolonner + `rowid` (`SearchIndexOrderBy`), så SQLite går indekset igennem i rækkefølge uden at sortere, og de rækker, en side springer over, aldrig læses i tabellen. NULL-modeller står først.
- **To forespørgsler:** `COUNT(*)` og derefter siden med `LIMIT/OFFSET`. Ligger siden efter sidste træffer, springes den anden over.
- **Store/små bogstaver:** NOCASE og `LIKE` ignorerer kun forskellen for a-z, så Æ/æ, Ø/ø og Å/å skelnes.
- `%` og `_` i filtrene escapes, så de matcher sig selv.
- **Målt** 2026-12-13 gennem API'et på `dmr_2026-10-11.db` (varm cache): nummer med historik (3 køretøjer) 0,01 s, stelnummer 0,01 s, TESLA + "model 3" + Registreret (41.209) 0,09 s, VOLKSWAGEN (1.365.262) side 1 og 2 0,34-0,37 s, præfikset "v" + Registreret (1.035.899) 0,68 s, VOLKSWAGEN + golf + Personbil + 2015-2020 (53.469) side 2.000 0,67 s. `EXPLAIN QUERY PLAN` viser nummer-indekset for nummer + mærke, søgeindekset (interval på `MaerkeNavn`) uden `TEMP B-TREE` for mærke og covering-indekset for stelnummer.

## Mærkeoversigten (`MaerkeOversigt`)
- **Tabellen** `MaerkeOversigt (MaerkeNavn TEXT NOT NULL COLLATE NOCASE PRIMARY KEY, VehicleCount, RegisteredCount)` i datasæt-filen: én række pr. mærke. Den er afledt af `Koeretoej` og ændres aldrig efter, den er bygget.
- **Bygges** af `ImportAsync` lige efter indekserne (`DmrDatasetSchema.CreateSummaries`) og af `EnsureIndexesAsync` for filer fra før den fandtes. SQL'en (`SelectMaerkeOversigtSql`) grupperer `MaerkeNavn COLLATE NOCASE` ved et covering-gennemløb af søgeindekset i mærkerækkefølge: målt 9,7 s alene og 13 s med indsættelse og samtidige opslag på 12.983.570 køretøjer. Det er for langsomt til hvert kald, derfor tabellen.
- **Store/små bogstaver:** mærker, der kun adskiller sig ved store og små bogstaver (a-z), er én række, ligesom mærkefilteret i søgningen. Navnet er den binært mindste stavemåde (`MIN`), dvs. den med flest store bogstaver. 5.973 mærker i `dmr_2026-10-11.db`. 39 køretøjer uden mærke er ikke med.
- **Registrerede** er `Status = 'Registreret'` (i søgeindekset, så det koster intet). Udløbne numre trækkes ikke fra, for `RegistreringNummerUdloebDato` ligger ikke i indekset.
- **Mangler tabellen** (lige efter en opdatering, før `EnsureIndexesAsync` er færdig), beregner `GetMaerkerAsync` den i forespørgslen. Svaret er det samme, men tager ~10-14 s, eller et fuldt gennemløb, hvis søgeindekset heller ikke findes endnu.
- **Paging i hukommelsen:** alle mærker, der passer til præfikset, læses (højst ~6.000 små rækker) og sideinddeles i C#, så den beregnede variant kun køres én gang pr. kald.

## Samme nummer på flere køretøjer (historik)
- **`RegistreringNummer` er ikke unik.** Eksporten har også de køretøjer, der tidligere havde nummeret (afmeldt, skrottet eller eksporteret), med `RegistreringNummerUdloebDato` sat til den dag, nummeret forlod dem. I `dmr_2026-10-11.db` sad 139.401 numre på 2-4 køretøjer: 106.880 havde præcis ét aktivt køretøj, 32.589 havde intet (alle afmeldt), og ét (`D1935`) havde to registrerede.
- **Opslaget vælger det aktive køretøj:** `Status = 'Registreret'` og nummeret ikke udløbet (`RegistreringNummerUdloebDato` er `NULL` eller dags dato eller senere, sammenlignet på de første 10 tegn med dagens danske dato). Ønskeplader har en udløbsdato i fremtiden (retten gælder 8 år) og tæller derfor som aktive.
- **Ellers den nyeste:** blandt flere aktive, eller når intet er aktivt, vinder den nyeste `StatusDato`, dvs. det køretøj, der havde nummeret senest. Opslaget giver derfor aldrig 404 for et nummer, der findes.
- Rækkerne sorteres efter indeksopslaget (`ActiveFirstOrderBy`, som `SearchVehiclesAsync` også bruger, så søgning på nummer viser det aktive køretøj først). Der er højst få rækker pr. nummer, så det koster intet (målt under 1 ms).
- Afmeldte køretøjer med et nummer, der ikke er genbrugt, returneres stadig. Klienten ser forskellen på `Status` og `RegistreringNummerUdloebDato`.

## Robusthed
- `XmlSerializer` ignorerer ukendte elementer, så nye felter i eksporten bryder ikke importen.
- **Et felt med en uventet værdi** kaster under deserialisering. Den post springes over, og importen fortsætter. De første 100 logges som warning med detaljer, resten tælles kun. Antallet står i `RecordsSkipped`.
- Set i praksis: `TraekkendeAksler` er en kommasepareret liste (fx `"1, 2"`) og ikke et tal, og `MotorInnovativTeknikAntal` er en decimal (g/km CO2). Begge er udvidet. Dukker et `int?`-felt op i skip-warnings, så skal det udvides på samme måde.
- **Ødelagt XML stopper importen.** Et ugyldigt tegn eller et forkert tag sætter `XmlReader` i fejltilstand, og derefter returnerer `ReadToFollowing` bare `false`. Importen kræver derfor, at readeren når `EndOfFile`, og fejler ellers, i stedet for at registrere et afkortet datasæt. `CheckCharacters = false` gør, at et escapet kontroltegn (`&#x1A;`) i et tekstfelt gemmes som tekst. Et råt kontroltegn er stadig en fejl.
- **Zip'ens CRC-32 tjekkes**, når XML'en er læst. Det gør .NET ikke selv. Er zip'en beskadiget (CRC, komprimerede data eller ulæselig), så sletter `ImportAsync` den, og næste kørsel henter den igen.
- **Skrivefejl stopper importen** (disk fuld, I/O-fejl). Kun parsing springer poster over.

## Kendte huller
- `KoeretoejBlokeringAarsagListe` er modelleret som liste, men der er kun set én årsag pr. køretøj.
- `TilladelseTypeDetaljeValg` har kun varianten `VariabelKombination` mappet (reference til et koblet køretøj). Andre varianter droppes stille.
- Kun den nyeste leasingperiode gemmes. De øvrige perioder for et leaset køretøj findes ikke i datasættet.
- Søgning på model, status, art og modelår kræver et mærke, nummer eller stelnummer. Uden et af dem ville forespørgslen læse hele tabellen (27-36 s).
- Eksporten indeholder ingen persondata (ingen ejer/bruger/CPR/CVR/adresse).

## Ydelse
Målt 2026-10-13 på en Intel i7-6600U (2 kerner) med NVMe-disk, uden for OneDrive. En fuld import tog før 13-14 timer i drift. I samme måling klarede den tidligere skrivevej alene ~4.800 → ~3.900 køretøjer/s (faldende), dvs. godt en time for 14 mio. poster. Resten kom fra udpakningen af ~120 GB, OneDrive-mappen og parsingen, der delte de 2 kerner med skrivningen.

| Del | Nu |
|---|---|
| Parsing alene (`XmlSerializer`, én tråd, direkte fra zip) | ~10.000 køretøjer/s, ~68 MB/s XML |
| Skrivning alene (14 mio. poster) | ~22.000 køretøjer/s, flad hele vejen |
| Hele importen, parsing + skrivning samtidig (udsnit, 112.128 poster) | ~6.200 køretøjer/s med Server GC (ASP.NET's standard), ~8.000/s med workstation GC |
| Sletning af dubletters børnerækker (14 mio.) | ~30 s |
| Indeksbygning efter indlæsning (14 mio.) | ~2,5 min |
| Mærkeoversigten efter indekserne (13 mio.) | ~10-15 s |

En fuld eksport (~14 mio. poster) tager derfor ~30-40 min + ~3 min til dubletter og indekser.

- **Ingen udpakning.** XML'en læses direkte fra zip-entry'en. Det er lige så hurtigt som fra en udpakket fil og sparer at skrive og læse ~120 GB på disken.
- **Kun primærnøglen under indlæsningen.** `KoeretoejIdent` kommer i tilfældig rækkefølge (målt), så et indeks, der vedligeholdes række for række, skrives tilfældige steder under hele importen. Kun primærnøglen vedligeholdes (dubletter findes gennem den), og `cache_size` på 1 GiB holder den i hukommelsen. Børnetabellernes og opslagsindekserne bygges bagefter i ét sorteret gennemløb hver (`CreateIndexes`).
- **Binding efter position** (`PreparedInsert`). Gennem `SqliteCommand` matches hver værdi med sin parameter efter navn to gange pr. række. Med ~110 kolonner pr. køretøj var det ~75 % af skrivetiden (6.650 → ~25.000 køretøjer/s).
- **Engangs-build:** `journal_mode=OFF`, `synchronous=OFF` og `locking_mode=EXCLUSIVE`. Filen slettes ved fejl, så der er ingen crash-sikkerhed at betale for. 500.000 køretøjer pr. transaktion, fordi hver commit skriver alle primærnøgle-sider, der er rørt siden sidst.
- **Parsing og skrivning på to tråde** med en begrænset kø imellem (`ParseQueueCapacity`). Kun skrivetråden rører `SqliteConnection`. Stopper skrivetråden, opdager parseren det, så den ikke blokerer for evigt på en fuld kø.
- `Pooling=False` på både skrive- og læseforbindelser. Ellers holder en pooled handle filen låst, så den ikke kan flyttes på plads eller slettes af `PruneAsync`.
- Hukommelse under import: op til ~1,5-2 GB (SQLite-cachen på 1 GiB + parsing).

## Faldgruber
- `RegistreringNummer` er `TEXT COLLATE NOCASE` på kolonnen, og forespørgslen skriver også `COLLATE NOCASE`. Kolonnens collation gør, at indekset bruges. Forespørgslens gør, at opslaget stadig er case-insensitivt mod filer bygget før kolonnen fik collation. Fjern ingen af dem.
- Fejler importen af andre grunde end en beskadiget zip, bliver zip'en liggende, og næste kørsel bruger den uden ny download.
- Et råt kontroltegn i eksporten får hver import til at fejle med en `XmlException`, der peger på linje og position. Det kan kun løses ved at filtrere tegnet væk, før XML'en læses.
