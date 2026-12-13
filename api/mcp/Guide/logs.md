# Log-søgning

`logs_search` søger i serverens egen log, fx efter fejlede DMR-indlæsninger eller fejl fra FTP-serveren. Den kræver master-nøglen.

## Felter
| Felt | Betydning | Regler |
|---|---|---|
| `level` | Kun ét level | `Verbose`, `Debug`, `Information`, `Warning`, `Error` eller `Fatal` |
| `text` | Tekst, som beskeden skal indeholde | Højst 500 tegn |
| `fromUtc` | Fra og med dette tidspunkt | UTC, ISO 8601 |
| `toUtc` | Før dette tidspunkt | UTC, ISO 8601 |
| `page` | Sidenummer | Starter ved 1 |
| `pageSize` | Linjer pr. side | 1-500, standard 50 |

Svaret har `items` (nyeste først med `timestampUtc`, `level`, `message`, `exception` og `properties`), `totalCount`, `page` og `pageSize`.

## Regler
- De nyeste linjer kommer først.
- Tider er UTC. Omregn fra dansk tid (UTC+1 om vinteren, UTC+2 om sommeren).
- Loggen holdes under 1 GiB, så de ældste linjer slettes, når den bliver for stor.
- Fejl fra FTP-serveren nævner de konfigurationsnøgler, der skal tjekkes (fx `Ftp:Host` eller `Ftp:Username`), aldrig værdierne.

## Arbejdsgange
### Find fejl omkring et tidspunkt
1. Omregn tidspunktet til UTC, og vælg et interval (fx en time før og efter).
2. `logs_search` med `level` = "Error", `fromUtc` og `toUtc`.
3. `logs_search` med `level` = "Warning" for samme interval.
4. Gruppér linjerne efter besked, og forklar dem. Hent flere sider med `page`, hvis `totalCount` er større.

Prompten `logs_find_errors` gør det samme.

## Eksempel
`logs_search` med `{ "request": { "level": "Error", "fromUtc": "2026-12-13T00:00:00Z" } }` → `{ "items": [ { "timestampUtc": "2026-12-13T05:00:12.345Z", "level": "Error", "message": "DMR ingest run … failed." } ], "totalCount": 1, "page": 1, "pageSize": 50 }`
