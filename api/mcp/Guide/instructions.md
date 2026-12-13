DMR API: en lokal kopi af Motorstyrelsens Digitale Motorregister (DMR) med opslag af danske køretøjer på registreringsnummer og søgning på stelnummer, mærke, model, status, art og modelår. Dataene hentes automatisk fra Motorstyrelsens eksport og opdateres typisk én gang om ugen. Serveren har de samme funktioner som REST-API'et under /api, og API-nøglen giver samme adgang begge steder.

- Tools hedder `<område>_<handling>` (fx `dmr_get_vehicle`), og hvert tool svarer til ét API-endpoint, som står sidst i beskrivelsen.
- Du ser kun de tools og prompts, API-nøglen har adgang til, og linjen `Adgang:` i hvert tool viser, hvem der kan bruge det. Mangler et tool, du har brug for, så har nøglen ikke adgang til det. Administration (`keys_*` og `logs_search`) kræver master-nøglen.
- Køretøjer slås op på registreringsnummeret uden mellemrum (fx AB12345) eller på det faste id `koeretoejIdent` (16 cifre) fra et tidligere svar. `dmr_get_all` søger med filtre og kræver mindst ét af `registreringNummer`, `stelNummer` og `maerkeNavn`. Den returnerer én side og `totalCount`, så brug antallet frem for at hente alle sider. Find et mærkes stavemåde med `dmr_get_maerker`. Id'er på API-nøgler er GUID'er. Find dem med `keys_get_all`, og gæt dem aldrig.
- Tidspunkter er UTC i ISO 8601. Datoer i køretøjsdata er rå tekst fra eksporten med tidszone (fx 2014-04-15+02:00).
- Køretøjsfelterne er rå værdier fra eksporten: flag er 1/0, og et felt uden værdi er udeladt i svaret (= ikke oplyst).
- Fejl starter med statuskoden: 400 = ret input, 404 = ukendt nummer eller id (en søgning uden træffere er en tom liste), 409 = konflikt, 5xx = prøv igen senere eller kontakt en administrator.
- Tools med `destructiveHint` (`keys_update`, `keys_rollover`, `keys_delete`) ændrer nøgler med det samme. Bekræft med brugeren først. Rå nøgler fra `keys_create` og `keys_rollover` vises kun én gang og skal gives direkte til brugeren.
- Tjek `health_get` (feltet `dmrDataFreshness`), hvis det betyder noget, hvor nye dataene er.
- Læs `get_guide` (uden topic) for begreber og arbejdsgange, før du arbejder i et område første gang.
