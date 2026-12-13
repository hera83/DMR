# API-nøgler

API-nøgler giver adgang til både REST-API'et og MCP med de samme rettigheder. Der er to slags: **master-nøglen**, som er sat i serverens konfiguration og kan alt, også administration, og **udstedte nøgler**, som laves med `keys_create` og kan bruge alt undtagen `keys_*` og `logs_search`. Alle `keys_*`-tools kræver master-nøglen.

## Felter
| Felt | Betydning | Regler |
|---|---|---|
| `id` | Nøglens id (GUID) | Find det med `keys_get_all` |
| `name` | Hvem eller hvad nøglen er til | Påkrævet, højst 200 tegn |
| `keyPreview` | De første 12 tegn af nøglen | Til at genkende nøglen |
| `key` | Den rå nøgle (`ak_` + 64 hex-tegn) | Kun i svaret fra `keys_create` og `keys_rollover`. Gemmes ikke og kan ikke hentes igen |
| `isActive` | Om nøglen virker | `false` spærrer den med det samme |
| `contactName` | Hvem der skal kontaktes om nøglen | Valgfri, højst 200 tegn |
| `contactNote` | Fri note, fx en mailadresse | Valgfri, højst 1000 tegn |
| `expiresAt` | Udløbstidspunkt (UTC) | Udeladt eller `null` = udløber aldrig |
| `rolledOverAt` | Hvornår nøglen sidst fik en ny værdi | UTC. Udeladt, hvis den aldrig er rullet over |

## Regler
- Deaktivering, udløb, sletning og rollover virker med det samme i både API'et og MCP.
- `keys_update` overskriver alle felter. Hent nøglen med `keys_get_by_id` først, og send de nuværende værdier med.
- Giv rå nøgler direkte til brugeren, og gem eller gentag dem ikke.
- Nøglen sendes i headeren `x-api-key`.

## Arbejdsgange
### Udsted en nøgle
1. `keys_get_all`: se, om modtageren allerede har en aktiv nøgle.
2. `keys_create` med `name` og evt. `contactName`, `contactNote` og `expiresAt`.
3. Giv brugeren `key` fra svaret.

Prompten `keys_issue_key` gør det samme.

### Rul en nøgle over
1. `keys_get_all`: find id'et.
2. Bekræft med brugeren, at den gamle værdi holder op med at virke med det samme.
3. `keys_rollover` med id'et, og giv brugeren den nye `key`.

### Spær en nøgle midlertidigt
1. `keys_get_by_id`: hent de nuværende værdier.
2. `keys_update` med de samme værdier og `isActive` = `false`.

## Eksempel
`keys_create` med `{ "request": { "name": "n8n-integration", "contactName": "Driften" } }` → `{ "id": "…", "name": "n8n-integration", "key": "ak_…", "keyPreview": "ak_3f2a9c1e5…", "isActive": true }`
