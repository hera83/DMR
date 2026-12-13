# Køretøjer (DMR)

`dmr_get_vehicle` slår et køretøj op på registreringsnummer i det nyeste datasæt og returnerer alle felter fra Motorstyrelsens eksport. Svaret har oplysninger om datasættet (`datasetSourceFileName`, `datasetSourceFileModifiedAt`, `datasetCreatedAt`) og køretøjet i `vehicle`.

## Felter
Felterne er rå værdier fra eksporten. Tal er tal, flag er 1 (ja) eller 0 (nej), og datoer er tekst med tidszone (fx `2014-04-15+02:00` eller `2014-04-15T10:06:01.000+02:00`). Felter uden værdi (null) er udeladt i svaret og betyder "ikke oplyst". Tomme lister er med. Hvert felt har en beskrivelse i tool'ets outputSchema. De vigtigste:

| Felt | Betydning | Regler |
|---|---|---|
| `koeretoejIdent` | Motorstyrelsens faste id for køretøjet | Ændrer sig ikke, når nummerpladen skifter |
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
- Opslag sker kun på det nuværende registreringsnummer. Der er ingen søgning på stelnummer, mærke eller model.
- Dataene kan være op til en uge gamle (eksporten kommer typisk ugentligt). Se `datasetSourceFileModifiedAt` eller `health_get`.
- Et leaset køretøj har kun den nyeste leasingperiode.
- Eksporten har ingen oplysninger om ejere eller brugere.
- 404 betyder, at nummeret ikke findes i det nyeste datasæt (fx et afmeldt nummer, der er genbrugt, eller en stavefejl), eller at der endnu ikke er indlæst data.

## Arbejdsgange
### Slå et køretøj op
1. `health_get`: tjek `dmrDataFreshness`, hvis alderen betyder noget.
2. `dmr_get_vehicle` med `registreringNummer` uden mellemrum.
3. Opsummér de felter, brugeren spørger om, og nævn `datasetSourceFileModifiedAt`.

Prompten `dmr_lookup_vehicle` gør det samme.

## Eksempel
`dmr_get_vehicle` med `{ "registreringNummer": "AB12345" }` → `{ "datasetSourceFileModifiedAt": "2026-10-11T17:56:13Z", "vehicle": { "registreringNummer": "AB12345", "maerkeNavn": "…", "modelNavn": "…", "drivmidler": [ … ] } }`
