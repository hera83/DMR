# Oversigt

DMR API holder en lokal kopi af Motorstyrelsens Digitale Motorregister (DMR). En baggrundsproces henter Motorstyrelsens eksport fra FTP fire gange i døgnet, og når der er en ny eksport (typisk én gang om ugen), bygges et nyt datasæt. Opslag sker altid i det nyeste datasæt. Eksporten indeholder ingen persondata (ingen ejere, brugere, CPR eller adresser).

## Begreber

| Begreb | Betydning | Tools | Guide-emne |
|---|---|---|---|
| Køretøj | Ét køretøj i DMR med alle felter fra eksporten, slået op på registreringsnummer eller fast id eller fundet med en søgning på nummer, stelnummer, mærke, model, status, art og modelår | `dmr_get_vehicle`, `dmr_get_by_id`, `dmr_get_all` | `dmr` |
| Mærke | Et mærke i datasættet med antal køretøjer i alt og registrerede. Stavemåden bruges som `maerkeNavn` i søgningen | `dmr_get_maerker` | `dmr` |
| Datasæt | Én indlæst eksport. Svaret fra `dmr_*` fortæller, hvilken eksport det kommer fra | `dmr_*`, `health_get` | `dmr`, `health` |
| Serverens status | Om serveren kører, og hvor friske dataene er | `health_get` | `health` |
| API-nøgle | Giver adgang til API'et og MCP. Master-nøglen kan alt, udstedte nøgler kan slå køretøjer op | `keys_*` | `keys` |
| Log | Serverens egen log, fx fejlede indlæsninger | `logs_search` | `logs` |

## Sammenhænge
- Et køretøj har et fast id (`koeretoejIdent`), mens registreringsnummeret kan skifte. Et nummer kan derfor have siddet på flere køretøjer, og opslag på nummer returnerer det aktive (se guide-emnet `dmr`). Opslag på id (`dmr_get_by_id`) rammer altid det samme køretøj, og `dmr_get_all` med `registreringNummer` viser alle køretøjer, der har haft nummeret.
- Datasættet opdateres, når Motorstyrelsen lægger en ny eksport. `health_get` viser alderen i `dmrDataFreshness.ageInDays`: under 8 dage er `Healthy`, 8-13 dage `Warning`, og 14 dage eller mere `Unhealthy`.
- Fejler indlæsningen, ligger fejlen i loggen (`logs_search` med `level` = "Error"). Det kræver master-nøglen.
- `dmr_get_all` kræver mindst ét af `registreringNummer`, `stelNummer` og `maerkeNavn` og returnerer én side ad gangen med `totalCount`. Alle felter for ét køretøj hentes bagefter med `dmr_get_by_id`. Den præcise stavemåde på et mærke findes med `dmr_get_maerker`.
- Prompts: `dmr_lookup_vehicle` og `dmr_find_vehicles` (alle nøgler), `keys_issue_key` og `logs_find_errors` (kun master-nøglen).
