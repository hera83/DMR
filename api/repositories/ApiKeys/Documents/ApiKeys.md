# ApiKeys (repository)

**Formål:** Opretter, henter, opdaterer, ruller og sletter udstedte API-nøgler.
**Brug det når:** opgaven handler om udstedte nøgler i tabellen `ApiKeys`, inkl. opslag ved authentication.
**Brug det ikke til:** master-nøglen. Den står i `ApiKeys:MasterKey` og tjekkes direkte i `ApiKeyAuthenticationHandler`.
**Tabeller/filer:** `ApiKeys` i `app.db`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle nøgler sorteret efter navn. Kun metadata, aldrig hash. |
| `GetByIdAsync(Guid id)` | Én nøgle, eller `null` hvis den ikke findes. |
| `GetValidByHashAsync(string keyHash)` | Aktiv, ikke-udløbet nøgle med det SHA-256-hash, eller `null`. Bruges kun af `ApiKeyAuthenticationHandler` ved hvert request. |
| `CreateAsync(CreateApiKeyDto dto)` | Genererer en rå nøgle, gemmer hash + preview og returnerer `IssuedApiKeyDto` med den rå nøgle. |
| `UpdateAsync(Guid id, UpdateApiKeyDto dto)` | Opdaterer navn, `IsActive`, kontaktoplysninger og `ExpiresAt`, eller `null`. |
| `RolloverAsync(Guid id)` | Ny rå nøgle på den eksisterende række, sætter `RolledOverAt`. `IssuedApiKeyDto` eller `null`. Den gamle nøgle virker ikke længere. |
| `DeleteAsync(Guid id)` | `true`, hvis rækken fandtes. |

## Faldgruber
- Den rå nøgle findes kun i `IssuedApiKeyDto` fra `CreateAsync` og `RolloverAsync`. Kun hash og preview gemmes.
- En nøgle spærres med `UpdateAsync` og `IsActive = false`. `DeleteAsync` fjerner den helt.
