# ApiKeys (repository)

**Formål:** Opretter, henter, opdaterer, ruller og sletter API-nøgler.
**Brug det når:** opgaven handler om standard-nøgler i tabellen `ApiKeys`, inkl. opslag ved authentication.
**Brug det ikke til:** master-nøglen. Den står i `ApiKeys:MasterKey` og tjekkes direkte i `ApiKeyAuthenticationHandler`.
**Tabeller/filer:** `ApiKeys` i `app.db`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle nøgler, nyeste først. Kun metadata, aldrig hash. |
| `GetByIdAsync(Guid id)` | Én nøgle, eller `null` hvis den ikke findes. |
| `GetValidByHashAsync(string keyHash)` | Nøglen med dette SHA-256-hash, hvis den er `IsActive` og ikke udløbet. Ellers `null`. Bruges af `ApiKeyAuthenticationHandler` ved hvert request. |
| `CreateAsync(CreateApiKeyDto dto)` | Opretter en aktiv nøgle ud fra et færdigt hash og preview. |
| `UpdateAsync(Guid id, UpdateApiKeyDto dto)` | Opdaterer navn, kontaktinfo, `IsActive` og `ExpiresAt`. `null` hvis den ikke findes. |
| `RolloverAsync(Guid id, RolloverApiKeyDto dto)` | Sætter nyt hash og preview og `RolledOverAt`. Den gamle nøgle virker ikke længere. `null` hvis den ikke findes. |
| `DeleteAsync(Guid id)` | Sletter rækken. `false` hvis den ikke findes. |

## Faldgruber
- Repositoriet ser aldrig rå nøgler. Kalderen genererer nøgle, hash og preview med `ApiKeyGenerator`.
- En nøgle deaktiveres (spærres) med `UpdateAsync` og `IsActive = false`. `DeleteAsync` fjerner den helt.
