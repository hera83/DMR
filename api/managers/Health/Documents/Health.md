# Health (manager)

**Formål:** Health check: er API'et oppe, og hvor friske er DMR-dataene?
**Brug det når:** opgaven handler om `GET /api/Health/Get`, MCP-tool'et `health_get` eller om at vurdere datafriskhed.
**Brug det ikke til:** at hente selve datasættene (brug `IDmrDatasetRepository`).
**Kombinerer:** `IDmrDatasetRepository` (nyeste datasæt) og `IDmrWorkerRunRepository` (kører en import?).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CheckAsync()` | Status, tidspunkt, svartid, oppetid, miljø, version og `DmrDataFreshness`. Kaster aldrig for gamle eller manglende data. Det rapporteres som `Warning`/`Unhealthy`. Fejler selve databaseopslaget, så bliver status `Unhealthy` med `ErrorMessage`. |

## Datafriskhed
Alderen måles på `SourceFileModifiedAt` (ændringstiden, FTP-serveren oplyste for kildefilen), ikke på hvornår importen blev færdig.

| Situation | Status | Besked |
|---|---|---|
| Under 8 dage | `Healthy` | ingen |
| 8-13 dage | `Warning` | "Afventer ny data fra Motorregisteret." |
| 14+ dage | `Unhealthy` | "Forældet data." |
| Intet datasæt, og ingen import kører | `Unhealthy` | "Der er endnu ikke modtaget data fra Motorregisteret." |
| Intet datasæt, men en import kører | `Warning` (`IngestInProgress = true`) | "Henter data fra Motorregisteret for første gang." |

Alle beskeder logges også (warning, dog information ved første import), så de kan findes via `GET /Logs/Search`.

## Faldgruber
- `HealthController` svarer 503 ved `Unhealthy` og ellers 200. `Warning` er 200, fordi API'et selv virker. `health_get` i MCP returnerer samme svar som data, også ved `Unhealthy`.
- En import, der crashede, efterlader en `DmrWorkerRuns`-række med `CompletedAt == null`. Før første datasæt viser health check så `Warning` for evigt. Står det på i urimelig lang tid, så tjek loggen.
- Endpointet er anonymt og bliver pollet ofte, så kun billige opslag i `app.db`. Datasæt-filerne åbnes aldrig.
