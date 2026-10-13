# DmrDatasets (repository)

**Formål:** Konverterer Motorstyrelsens DMR-eksport (`ESStatistikListeModtag`, en zip med en XML-fil på ~120 GB) til en SQLite-fil pr. datasæt, holder styr på datasættene og slår køretøjer op i det nyeste.
**Brug det når:** opgaven handler om de indlæste DMR-data: import, oprydning af gamle datasæt eller opslag af køretøjer.
**Brug det ikke til:** at hente eksporten fra FTP (det er `services/Ftp`) eller at styre selve indlæsningsforløbet (det er `managers/DmrIngest`).
**Tabeller/filer:**
- Tabellen `DmrDatasets` i `app.db` (én række pr. datasæt)
- Datasæt-filerne `app_dbs/dmr_<yyyy-MM-dd>.db` (+ `-wal`/`-shm`), én pr. række i `DmrDatasets`
- Scratch-mappen `app_files/DmrImport/`, som zip'en pakkes ud i under import

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetLatestAsync()` | Det nyeste datasæt (efter `CreatedAt`), eller `null` hvis intet er indlæst. "Det aktuelle datasæt" betyder altid dette. |
| `ImportAsync(ImportDmrDatasetDto dto)` | Pakker zip'en ud, streamer XML'en ind i en ny `dmr_<dato>.db`, registrerer rækken og rydder scratch og zip op. Tager timer på den fulde eksport, så den må aldrig awaites i et HTTP-request. Returnerer datasættet + antal importerede/sprungne køretøjer. |
| `PruneAsync(int keep)` | Beholder de `keep` nyeste datasæt og sletter resten: både række og fil. Returnerer antal slettede. |
| `GetVehicleByRegistreringNummerAsync(string registreringNummer)` | Slår et køretøj op (case-insensitivt) i det nyeste datasæt, inkl. underlister. `null` hvis intet datasæt findes, eller nummeret ikke findes. Hurtig: ét indekseret opslag + seks små forespørgsler. |

## Filer
- `DmrDatasetRepository.cs`: tabellen, stier, oprydning. `DmrDatasetRepository.Import.cs`: unpack + XML→SQLite. `DmrDatasetRepository.Vehicles.cs`: opslag.
- `DmrDatasetSchema.cs`: kolonnelisterne, der styrer både `CREATE TABLE` og `INSERT`, så de aldrig kan drive fra hinanden.
- `VehicleBatchWriter.cs`: forberedte, genbrugte `INSERT`/`DELETE`-kommandoer og batch-transaktioner.
- `Mappers/KoeretoejMapper.cs`: `SqliteDataReader` → `Koeretoej*Dto`. `Mappers/DmrDatasetMapper.cs`: EF-mapper til `DmrDatasets`.
- `Dtos/Xml/`: ~40 klasser, der spejler eksportens XML 1:1 til `XmlSerializer`. Alle bruger namespacet i `DmrXmlNamespace.Value`.

## Datasæt-filen
- Navnet dateres efter **XML-filens egen last-write-tid** (bevaret fra zip-entry'en), ikke importdagen. En sen eller gentaget import får derfor samme navn som de data, den indeholder.
- Filen genopbygges altid fra bunden. Peger en ældre række på samme filnavn, så erstattes den i samme `SaveChanges` som den nye række (unikt indeks på `DatabaseFileName` som sikkerhedsnet).
- Tabeller: `Koeretoej` (én række pr. køretøj, `KoeretoejIdent` er primærnøgle) + børnetabellerne `KoeretoejAnvendelse`, `KoeretoejSupplerendeKarrosseri`, `KoeretoejDrivmiddel`, `KoeretoejUdstyr`, `KoeretoejBlokeringAarsag` og `KoeretoejTilladelse`.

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

## Robusthed pr. køretøj
- `XmlSerializer` ignorerer ukendte elementer, så nye felter i eksporten bryder ikke importen.
- Et felt med en uventet værdi kaster dog under deserialisering. Hvert `<Statistik>` fanges derfor for sig, logges som warning og springes over. Importen fortsætter. Antallet står i `RecordsSkipped`.
- Set i praksis: `TraekkendeAksler` er en kommasepareret liste (fx `"1, 2"`) og ikke et tal, og `MotorInnovativTeknikAntal` er en decimal (g/km CO2). Begge er udvidet. Dukker et `int?`-felt op i skip-warnings, så skal det udvides på samme måde.

## Kendte huller
- **`KoeretoejIdent` er ikke unik i hele eksporten.** En fuld kørsel ramte et par tusinde gentagne id'er flere millioner køretøjer inde. `VehicleBatchWriter.Add` fanger constraint-fejlen (SQLite 19), sletter køretøjet og alle dets børnerækker og indsætter den nye forekomst: "sidste vinder".
- `KoeretoejBlokeringAarsagListe` er modelleret som liste, men der er kun set én årsag pr. køretøj.
- `TilladelseTypeDetaljeValg` har kun varianten `VariabelKombination` mappet (reference til et koblet køretøj). Andre varianter droppes stille.
- Opslag sker kun på `RegistreringNummer`. `StelNummer` er indekseret, men har endnu ingen metode.
- Eksporten indeholder ingen persondata (ingen ejer/bruger/CPR/CVR/adresse).

## Ydelse
- **Parsing og skrivning kører på to tråde** med en begrænset `BlockingCollection` imellem (`ParseQueueCapacity`). Det er den største gevinst. Kun skrivetråden rører `SqliteConnection`.
- **Batch-transaktioner** på 20.000 køretøjer (`BatchSize`) og forberedte, genbrugte kommandoer.
- `PRAGMA journal_mode=WAL; synchronous=NORMAL; cache_size=-200000; temp_store=MEMORY; mmap_size=268435456`.
- **Opslagsindekserne** (`RegistreringNummer`, `StelNummer`) bygges først, når alle rækker er inde. Børnetabellernes `KoeretoejIdent`-indeks oprettes med tabellerne, fordi dublet-håndteringen sletter på dem under importen.
- `Pooling=False` på både skrive- og læseforbindelser. Ellers holder en pooled handle filen låst, så en genimport eller `PruneAsync` ikke kan slette den.

## Faldgruber
- `RegistreringNummer` er `TEXT COLLATE NOCASE` på kolonnen, og forespørgslen skriver også `COLLATE NOCASE`. Kolonnens collation gør, at indekset bruges. Forespørgslens gør, at opslaget stadig er case-insensitivt mod filer bygget før kolonnen fik collation. Fjern ingen af dem.
- `ImportAsync` sletter zip-filen efter en vellykket import. Fejler importen, bliver zip og udpakkede filer liggende til fejlsøgning. De udpakkede filer ryddes ved næste import, og zip'en overskrives ved næste download.
