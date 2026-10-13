# DmrWorkerRuns (repository)

**Formål:** Logger hver kørsel af DMR-indlæsningen (start, udfald, kildefil).
**Brug det når:** opgaven handler om, hvornår indlæsningen sidst kørte, og hvordan det gik.
**Brug det ikke til:** selve datasættene (det er `DmrDatasets`).
**Tabeller/filer:** `DmrWorkerRuns` i `app.db`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `StartAsync()` | Indsætter og gemmer en ny række med det samme (`CreatedAt` = start). |
| `CompleteAsync(Guid id, CompleteDmrWorkerRunDto dto)` | Sætter `CompletedAt` og udfaldet. `false` hvis rækken ikke findes. |
| `HasSucceededSinceAsync(DateTime since)` | `true`, hvis en kørsel er afsluttet med succes på eller efter `since` (UTC). |
| `HasActiveRunAsync()` | `true`, hvis en kørsel endnu ikke er afsluttet (`CompletedAt == null`). |

## Faldgruber
- Rækken gemmes ved start, så en kørsel, der crasher, efterlades synligt med `CompletedAt == null`. `HasActiveRunAsync` kan derfor ikke skelne en kørsel, der er i gang, fra en, der er crashet.
- Kald `CompleteAsync` med `CancellationToken.None` i en `finally`, så udfaldet også gemmes ved nedlukning.
