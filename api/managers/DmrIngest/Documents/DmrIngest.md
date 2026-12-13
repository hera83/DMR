# DmrIngest (manager)

**Formål:** Én kørsel af DMR-indlæsningen: list FTP → spring over, hvis uændret → hent → importér → ryd gamle datasæt op. Desuden vedligehold af det aktuelle datasæts indekser.
**Brug det når:** opgaven handler om at hente og indlæse en ny DMR-eksport, eller om at vide, om det er sket for nylig.
**Brug det ikke til:** opslag af køretøjer (brug `IDmrDatasetRepository` direkte).
**Kombinerer:** `IFtpService`, `IDmrDatasetRepository` og `IDmrWorkerRunRepository`. Kaldes af `DmrWorker`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `HasSucceededSinceAsync(DateTime since)` | `true`, hvis en kørsel er lykkedes på eller efter `since` (UTC). Bruges af `DmrWorker` til at afgøre, om det aktuelle tidsvindue allerede er klaret. |
| `EnsureIndexesAsync()` | Tilføjer søgeindekset og mærkeoversigten til det aktuelle datasæt, hvis de mangler (`IDmrDatasetRepository.EnsureIndexesAsync`). Logger og sluger fejl, så `DmrWorker` altid går videre til `RunAsync`. Kaldes af `DmrWorker` først i hvert gennemløb, også ved opstart. |
| `RunAsync()` | Kører hele forløbet én gang og logger det som én `DmrWorkerRuns`-række. Returnerer `true` ved succes (også "Database is up to date."). Fanger og logger alle fejl undtagen nedlukning (annullering af dens egen token). |

## Forløb
1. `StartAsync` gemmer kørselsrækken med det samme, så et crash kan ses.
2. Nyeste fil i FTP-mappen `ESStatistikListeModtag` (efter `ModifiedAt`).
3. Samme navn og ændringstid som nyeste datasæt → succes uden download.
4. `DownloadFileAsync` (springes over eller genoptages, hvis zip'en allerede ligger der helt eller delvist) → `ImportAsync` (~30-40 min på den fulde eksport) → `PruneAsync(2)`.
5. `CompleteAsync` i `finally` med `CancellationToken.None`.

## Faldgruber
- Fejl fra FTP-serveren kommer som `FtpException` med en dansk besked (host, port og konfigurationsnøgler), og den står i `ErrorMessage`.
- Ved nedlukning midt i en kørsel gemmes rækken med `Succeeded = null`. En `OperationCanceledException` fra en timeout i FTP eller SQLite er derimod en fejlet kørsel.
- En fejlet kørsel prøves igen efter 15 min (`DmrWorker`). Zip'en bliver liggende, så det koster ikke en ny download. Kun en beskadiget zip slettes og hentes igen.
- Mangler FTP-serverens ændringstid, så hentes filen altid igen, fordi det ikke kan afgøres sikkert, om den er ændret.
