# Logs (repository)

**Formål:** Søger i Serilogs log-database.
**Brug det når:** opgaven handler om at læse eller søge i appens logs.
**Brug det ikke til:** at skrive logs (brug `ILogger<T>`) eller at rydde op i `log.db` (det gør `LogCleanupWorker`).
**Tabeller/filer:** tabellen `Logs` i `app_dbs/log.db` (ADO.NET, read-only). Stien kommer fra `LogDatabaseSettings`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchLogsDto dto)` | Én side af de matchende log-linjer, nyeste først, plus det samlede antal. Filtre (kombineres med AND): `Levels` (case-insensitivt), `From`/`To` (UTC, inklusive), `SearchText` (delstreng i besked og exception), `HasException`. `PageSize` er 50 som standard og højst 500. |

## Faldgruber
- Findes `log.db` eller tabellen `Logs` endnu ikke (ingen log-linje er skrevet), så returneres en tom side.
- `Timestamp` gemmes som tekst (`yyyy-MM-ddTHH:mm:ss.fff`, UTC). Filtrering sker ved tekst-sammenligning, så formatet i `LogMapper.TimestampFormat` skal matche sinken.
- Forbindelsen åbnes med `Mode=ReadOnly` og `busy_timeout`, så en søgning aldrig blokerer eller skriver i databasen.
