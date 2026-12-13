# Køretøjer (DMR)

`dmr_get_vehicle` slår et køretøj op på registreringsnummer, `dmr_get_by_id` henter et køretøj på dets faste id (`koeretoejIdent`), `dmr_get_all` søger efter køretøjer med filtre og paging, og `dmr_get_maerker` viser mærkerne med antal køretøjer. Alle fire arbejder i det nyeste datasæt, og svaret har oplysninger om datasættet (`datasetSourceFileName`, `datasetSourceFileModifiedAt`, `datasetCreatedAt`). `dmr_get_vehicle` og `dmr_get_by_id` returnerer alle felter fra Motorstyrelsens eksport i `vehicle`. `dmr_get_all` returnerer én side i `items` med de felter, der skiller køretøjerne ad, plus `totalCount`, `page` og `pageSize`.

## Felter
Felterne er rå værdier fra eksporten. Tal er tal, flag er 1 (ja) eller 0 (nej), og datoer er tekst med tidszone (fx `2014-04-15+02:00` eller `2014-04-15T10:06:01.000+02:00`). Felter uden værdi (null) er udeladt i svaret og betyder "ikke oplyst". Tomme lister er med. Hvert felt har en beskrivelse i tool'ets outputSchema. De vigtigste:

| Felt | Betydning | Regler |
|---|---|---|
| `koeretoejIdent` | Motorstyrelsens faste id for køretøjet, 16 cifre | Ændrer sig ikke, når nummerpladen skifter. Bruges i `dmr_get_by_id` |
| `registreringNummer` | Nummerpladen | Opslag er uden mellemrum, store og små bogstaver er ligegyldige |
| `stelNummer` | Stelnummer (VIN) | – |
| `koeretoejArtNavn` | Art, fx Personbil eller Varebil | – |
| `maerkeNavn`, `modelNavn`, `variantNavn` | Mærke, model og variant | Samme model kan stå på flere måder (fx både "3" og "Model 3") |
| `status`, `statusDato` | Fx Registreret, Afmeldt, Skrottet eller Eksporteret | – |
| `foersteRegistreringDato` | Første registrering | Også i udlandet ved import |
| `totalVaegt`, `egenVaegt` | Vægte | kg |
| `motorStoersteEffekt`, `motorSlagVolumen` | Effekt og slagvolumen | kW og cm³ |
| `normNavn` | Miljønorm, fx Euro 6 | – |
| `synSynsDato`, `synSynsResultat` | Seneste syn | Fx Godkendt |
| `leasingGyldigFra`, `leasingGyldigTil` | Den nyeste leasingperiode | null, hvis ikke leaset |
| `drivmidler` | Drivmidler med forbrug og CO2 | To rækker for en hybrid |
| `udstyr`, `tilladelser`, `blokeringAarsager`, `supplerendeKarrosserier`, `anvendelser` | Lister | Tomme, når der ikke er noget |

Et element i `items` fra `dmr_get_all` har `koeretoejIdent`, `registreringNummer`, `stelNummer`, `koeretoejArtNavn`, `maerkeNavn`, `modelNavn`, `variantNavn`, `modelAar`, `farveNavn`, `foersteRegistreringDato`, `status`, `statusDato` og `registreringNummerUdloebDato`. Resten hentes med `dmr_get_by_id`.

## Søgning med `dmr_get_all`
Filtrene ligger i `request` og kombineres med AND. Mindst ét af de tre første skal være sat, for kun de har et indeks. De øvrige indsnævrer det, de tre finder.

| Filter | Matcher | Eksempel |
|---|---|---|
| `registreringNummer` | Præcis, store og små bogstaver er ligegyldige. Alle køretøjer, der har haft nummeret | `AB12345` |
| `stelNummer` | Præcis | `WVWZZZ1KZCM623659` |
| `maerkeNavn` | Starten af mærket, store og små bogstaver er ligegyldige (a-z) | `volks` finder VOLKSWAGEN |
| `modelNavn` | Indeholder, store og små bogstaver er ligegyldige (a-z) | `golf` |
| `status` | Præcis | `Registreret` |
| `koeretoejArtNavn` | Præcis | `Personbil` |
| `modelAarFra`, `modelAarTil` | Modelår fra og med / til og med | `2015`, `2020` |
| `page`, `pageSize` | Side (fra 1) og antal pr. side (1-100, standard 25) | – |

- **Rækkefølge:** søgning på `registreringNummer` eller `stelNummer` giver det aktive køretøj først (samme regel som `dmr_get_vehicle`) og derefter resten efter nyeste `statusDato`. Søgning på `maerkeNavn` alene sorteres efter mærke, model, status, art og modelår. Køretøjer uden model står først.
- **Store resultater:** et mærke kan give over en million træffere (VOLKSWAGEN har ~1,4 mio. rækker i alt). Brug `totalCount` til at svare på "hvor mange", og indsnævr med `status` Registreret og `koeretoejArtNavn` frem for at hente alle sider.
- **Ingen træffere** er en tom liste med `totalCount` 0, ikke en fejl. Prøv et kortere `maerkeNavn` eller `modelNavn`.
- **Æ, ø, å og andre tegn uden for a-z** skelner mellem store og små bogstaver i `maerkeNavn`, `modelNavn` og `koeretoejArtNavn`. Mærker og modeller står med store bogstaver i eksporten, arter med stort forbogstav (fx Påhængsvogn).
- En søgning tager typisk under et sekund, også på store mærker.

## Mærkelisten med `dmr_get_maerker`
Mærkerne i det nyeste datasæt (ca. 6.000) med `vehicleCount` (alle køretøjer med mærket uanset status) og `registeredCount` (status Registreret). Sorteret med flest registrerede først, derefter flest i alt og navn. Filtrér med `maerkeNavn` (starter med, store og små bogstaver er ligegyldige for a-z), og sideinddel med `page` og `pageSize` (1-500, standard 100).

- Brug den til at finde den præcise stavemåde, før du søger med `dmr_get_all`: eksporten har fx både `VOLKSWAGEN`, `Volkswagen/Knaus` og `MERCEDES BENZ` ved siden af `MERCEDES-BENZ`. Et kort præfiks (fx `merc`) viser alle varianterne.
- Stavemåder, der kun adskiller sig ved store og små bogstaver, er samlet i én række, fordi `dmr_get_all` heller ikke skelner.
- Den svarer også på "hvor mange køretøjer har mærket" uden en søgning. `dmr_get_all` med `maerkeNavn` tæller også mærker, der starter med samme tekst (fx `Volkswagen/Knaus` under `volkswagen`), så tallene kan afvige en smule.
- Registrerede tæller status Registreret, også hvis nummeret er udløbet.

## Regler
- `dmr_get_by_id` rammer altid det samme køretøj, også når det er afmeldt, og nummeret nu sidder på et andet. Brug den, når du har id'et fra et tidligere svar og skal hente det samme køretøj igen.
- Et registreringsnummer kan have siddet på flere køretøjer, fx et gammelt afmeldt køretøj og det, der kører med nummeret i dag. `dmr_get_vehicle` returnerer altid ét køretøj: det aktive, dvs. `status` Registreret og et nummer, der ikke er udløbet (`registreringNummerUdloebDato` mangler eller er i dag eller senere, som på en ønskeplade). Er intet af køretøjerne aktivt, returneres det, der havde nummeret senest (nyeste `statusDato`). Se på `status` og `registreringNummerUdloebDato` for at vide, om køretøjet stadig kører med nummeret. Hele historikken får du med `dmr_get_all` og `registreringNummer`.
- Et stelnummer kan også stå på flere rækker (fx en oprettelse og den senere registrering). `dmr_get_all` med `stelNummer` viser dem alle.
- Dataene kan være op til en uge gamle (eksporten kommer typisk ugentligt). Se `datasetSourceFileModifiedAt` eller `health_get`.
- Et leaset køretøj har kun den nyeste leasingperiode.
- Eksporten har ingen oplysninger om ejere eller brugere.
- 404 betyder, at nummeret eller id'et ikke findes i det nyeste datasæt (fx en stavefejl), eller at der endnu ikke er indlæst data. `dmr_get_all` giver kun 404, når der ikke er indlæst data.
- 400 fra `dmr_get_all` betyder, at ingen af `registreringNummer`, `stelNummer` og `maerkeNavn` er sat, eller at et filter er ugyldigt (fx `modelAarFra` større end `modelAarTil`).

## Arbejdsgange
### Slå et køretøj op
1. `health_get`: tjek `dmrDataFreshness`, hvis alderen betyder noget.
2. `dmr_get_vehicle` med `registreringNummer` uden mellemrum.
3. Opsummér de felter, brugeren spørger om, og nævn `datasetSourceFileModifiedAt`.

Prompten `dmr_lookup_vehicle` gør det samme.

### Find køretøjer ud fra en beskrivelse
1. Nævnes et mærke, så find stavemåden med `dmr_get_maerker` og begyndelsen af navnet.
2. Oversæt beskrivelsen til filtre: nummerplade → `registreringNummer`, VIN → `stelNummer`, ellers `maerkeNavn` og evt. `modelNavn`, `status`, `koeretoejArtNavn` og modelår.
3. `dmr_get_all` med filtrene. Er `totalCount` stort, så giv antallet, og indsnævr frem for at hente alle sider.
4. Vis listen med nummerplade, mærke, model, modelår, status og `koeretoejIdent`.
5. `dmr_get_by_id` med `koeretoejIdent` for de køretøjer, brugeren vil se nærmere på.

Prompten `dmr_find_vehicles` gør det samme.

### Hvor mange køretøjer har et mærke?
1. `dmr_get_maerker` med begyndelsen af mærket, fx `tesla`.
2. Svar med `registeredCount` (indregistreret nu) og `vehicleCount` (i alt, også afmeldte og skrottede), og nævn varianterne, hvis der er flere.

### Se, hvilke køretøjer der har haft en nummerplade
1. `dmr_get_all` med `registreringNummer`. Det aktive køretøj står først.
2. `dmr_get_by_id` med `koeretoejIdent` for et af dem.

### Hent et køretøj, du kender id'et på
1. Tag `koeretoejIdent` fra et tidligere svar (`items[]` i `dmr_get_all` eller `vehicle` i `dmr_get_vehicle`).
2. `dmr_get_by_id` med `koeretoejIdent`.

## Eksempel
`dmr_get_vehicle` med `{ "registreringNummer": "AB12345" }` → `{ "datasetSourceFileModifiedAt": "2026-10-11T17:56:13Z", "vehicle": { "registreringNummer": "AB12345", "maerkeNavn": "…", "modelNavn": "…", "drivmidler": [ … ] } }`

`dmr_get_by_id` med `{ "koeretoejIdent": "9000000004563433" }` → samme form med det køretøj, der har id'et.

`dmr_get_maerker` med `{ "request": { "maerkeNavn": "tes", "pageSize": 3 } }` → `{ "items": [ { "maerkeNavn": "TESLA", "vehicleCount": 109303, "registeredCount": 100928 }, … ], "totalCount": 3, "page": 1, "pageSize": 3 }`

`dmr_get_all` med `{ "request": { "maerkeNavn": "tesla", "modelNavn": "model 3", "status": "Registreret", "pageSize": 2 } }` → `{ "items": [ { "koeretoejIdent": "9000000004563433", "registreringNummer": "DN10440", "maerkeNavn": "TESLA", "modelNavn": "Model 3", "status": "Registreret", … }, … ], "totalCount": 41209, "page": 1, "pageSize": 2 }`
