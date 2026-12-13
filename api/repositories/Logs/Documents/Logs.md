# Logs (repository)

**Formål:** Søger i Serilogs log-database.
**Brug det når:** opgaven handler om at læse eller søge i appens logs.
**Brug det ikke til:** at skrive logs (brug `ILogger<T>`) eller at rydde op i `log.db` (det gør `LogCleanupWorker`).
**Tabeller/filer:** tabellen `Logs` i `app_dbs/log.db` (ADO.NET, read-only). Stien kommer fra `LogDatabaseSettings`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchLogsDto search)` | Én side af de matchende log-linjer, nyeste først (`ORDER BY id DESC`), plus det samlede antal (`LogSearchResultDto`). Filtre (kombineres med AND): `Level` (præcis værdi, fx `Error`), `Text` (delstreng i den renderede besked), `FromUtc` (inklusive) og `ToUtc` (eksklusive). `Page` starter ved 1, og `PageSize` er 50 som standard og højst 500 (`MaxPageSize`). |

## Faldgruber
- Findes `log.db` endnu ikke, så returneres en tom side.
- `Timestamp` gemmes som tekst (`yyyy-MM-ddTHH:mm:ss.fff`, UTC). Filtrering sker ved tekst-sammenligning, så formatet i `TimestampFormat` skal matche sinken.
- `Level` sammenlignes præcist, så brug sinkens værdier: `Verbose`, `Debug`, `Information`, `Warning`, `Error`, `Fatal`.
- Forbindelsen åbnes med `Mode=ReadOnly`, så en søgning aldrig skriver i databasen.
