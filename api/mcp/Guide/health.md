# Serverens status

`health_get` fortæller, om serveren kører, og hvor friske DMR-dataene er. Brug den til at tjekke forbindelsen, til at kende serverens tid og før et opslag, hvis alderen på dataene betyder noget.

## Felter
| Felt | Betydning | Regler |
|---|---|---|
| `status` | Samlet status | `Healthy`, `Warning` eller `Unhealthy` |
| `timestampUtc` | Serverens tid | UTC |
| `responseTimeMs`, `uptimeSeconds` | Svartid og oppetid | – |
| `environment`, `version` | Miljø og version | Fx `Production` |
| `dmrDataFreshness.status` | Datasættets status | Under 8 dage: `Healthy`, 8-13 dage: `Warning`, 14 dage eller mere: `Unhealthy` |
| `dmrDataFreshness.ageInDays` | Datasættets alder i dage | Målt fra `sourceFileModifiedAt` |
| `dmrDataFreshness.sourceFileModifiedAt` | Hvornår Motorstyrelsen lagde eksporten | UTC |
| `dmrDataFreshness.ingestInProgress` | Den allerførste indlæsning kører | Kun når der endnu ikke er data |
| `dmrDataFreshness.message` | Forklaring, når status ikke er `Healthy` | Fx "Forældet data.". Udeladt ved `Healthy` |
| `errorMessage` | Selve tjekket fejlede | Udeladt, når tjekket lykkedes |

## Regler
- `Unhealthy` er et svar og ikke en fejl. I REST-API'et svarer samme kald 503 med samme indhold, så monitorer kan alarmere.
- Er dataene forældede, så fejler indlæsningen sandsynligvis. En administrator kan finde fejlen med `logs_search`.

## Arbejdsgange
### Tjek, om dataene er friske
1. `health_get`: se `dmrDataFreshness.status` og `ageInDays`.
2. Er status `Warning` eller `Unhealthy`, så fortæl brugeren, hvor gamle dataene er (`sourceFileModifiedAt`).

## Eksempel
`health_get` → `{ "status": "Healthy", "timestampUtc": "2026-12-13T10:00:00Z", "dmrDataFreshness": { "status": "Healthy", "ageInDays": 2.1 } }`
