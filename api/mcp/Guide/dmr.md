# Køretøjer (DMR)

`dmr_get_vehicle` slår et køretøj op på registreringsnummer, og `dmr_get_by_id` henter et køretøj på dets faste id (`koeretoejIdent`). Begge slår op i det nyeste datasæt og returnerer alle felter fra Motorstyrelsens eksport. Svaret har oplysninger om datasættet (`datasetSourceFileName`, `datasetSourceFileModifiedAt`, `datasetCreatedAt`) og køretøjet i `vehicle`.

## Felter
Felterne er rå værdier fra eksporten. Tal er tal, flag er 1 (ja) eller 0 (nej), og datoer er tekst med tidszone (fx `2014-04-15+02:00` eller `2014-04-15T10:06:01.000+02:00`). Felter uden værdi (null) er udeladt i svaret og betyder "ikke oplyst". Tomme lister er med. Hvert felt har en beskrivelse i tool'ets outputSchema. De vigtigste:

| Felt | Betydning | Regler |
|---|---|---|
| `koeretoejIdent` | Motorstyrelsens faste id for køretøjet, 16 cifre | Ændrer sig ikke, når nummerpladen skifter. Bruges i `dmr_get_by_id` |
| `registreringNummer` | Nummerpladen | Opslag er uden mellemrum, store og små bogstaver er ligegyldige |
| `stelNummer` | Stelnummer (VIN) | – |
| `koeretoejArtNavn` | Art, fx Personbil eller Varebil | – |
| `maerkeNavn`, `modelNavn`, `variantNavn` | Mærke, model og variant | – |
| `status`, `statusDato` | Fx Registreret, Afmeldt, Skrottet eller Eksporteret | – |
| `foersteRegistreringDato` | Første registrering | Også i udlandet ved import |
| `totalVaegt`, `egenVaegt` | Vægte | kg |
| `motorStoersteEffekt`, `motorSlagVolumen` | Effekt og slagvolumen | kW og cm³ |
| `normNavn` | Miljønorm, fx Euro 6 | – |
| `synSynsDato`, `synSynsResultat` | Seneste syn | Fx Godkendt |
| `leasingGyldigFra`, `leasingGyldigTil` | Den nyeste leasingperiode | null, hvis ikke leaset |
| `drivmidler` | Drivmidler med forbrug og CO2 | To rækker for en hybrid |
| `udstyr`, `tilladelser`, `blokeringAarsager`, `supplerendeKarrosserier`, `anvendelser` | Lister | Tomme, når der ikke er noget |

## Regler
- Opslag sker på registreringsnummeret (`dmr_get_vehicle`) eller på det faste id (`dmr_get_by_id`). Der er ingen søgning på stelnummer, mærke eller model.
- `dmr_get_by_id` rammer altid det samme køretøj, også når det er afmeldt, og nummeret nu sidder på et andet. Brug den, når du har id'et fra et tidligere svar og skal hente det samme køretøj igen.
- Et registreringsnummer kan have siddet på flere køretøjer, fx et gammelt afmeldt køretøj og det, der kører med nummeret i dag. Svaret er altid ét køretøj: det aktive, dvs. `status` Registreret og et nummer, der ikke er udløbet (`registreringNummerUdloebDato` mangler eller er i dag eller senere, som på en ønskeplade). Er intet af køretøjerne aktivt, returneres det, der havde nummeret senest (nyeste `statusDato`). Se på `status` og `registreringNummerUdloebDato` for at vide, om køretøjet stadig kører med nummeret.
- Dataene kan være op til en uge gamle (eksporten kommer typisk ugentligt). Se `datasetSourceFileModifiedAt` eller `health_get`.
- Et leaset køretøj har kun den nyeste leasingperiode.
- Eksporten har ingen oplysninger om ejere eller brugere.
- 404 betyder, at nummeret eller id'et ikke findes i det nyeste datasæt (fx en stavefejl), eller at der endnu ikke er indlæst data.

## Arbejdsgange
### Slå et køretøj op
1. `health_get`: tjek `dmrDataFreshness`, hvis alderen betyder noget.
2. `dmr_get_vehicle` med `registreringNummer` uden mellemrum.
3. Opsummér de felter, brugeren spørger om, og nævn `datasetSourceFileModifiedAt`.

Prompten `dmr_lookup_vehicle` gør det samme.

### Hent et køretøj, du kender id'et på
1. Tag `vehicle.koeretoejIdent` fra et tidligere svar.
2. `dmr_get_by_id` med `koeretoejIdent`.

## Eksempel
`dmr_get_vehicle` med `{ "registreringNummer": "AB12345" }` → `{ "datasetSourceFileModifiedAt": "2026-10-11T17:56:13Z", "vehicle": { "registreringNummer": "AB12345", "maerkeNavn": "…", "modelNavn": "…", "drivmidler": [ … ] } }`

`dmr_get_by_id` med `{ "koeretoejIdent": "9000000004563433" }` → samme form med det køretøj, der har id'et.
