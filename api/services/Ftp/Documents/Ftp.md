# Ftp (service)

**Formål:** Lister og henter filer fra Motorstyrelsens FTP-server, hvor DMR-eksporten (`ESStatistikListeModtag`) lægges.
**Brug det når:** noget skal hentes fra FTP-serveren.
**Brug det ikke til:** at læse eller importere eksporten (det er `repositories/DmrDatasets`).
**Eksternt system og konfiguration:** FTP/FTPS via [FluentFTP](https://github.com/robinrodricks/FluentFTP) (MIT). Light pattern uden HTTP: sektionen `Ftp` (`Host`, `Port`, `Username`, `Password`, `UseEncryption`, `RemoteBasePath`) læses ved hvert kald. `Username`/`Password` er secrets.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ListFilesAsync(string remoteDirectory)` | Indholdet af en mappe (filer og undermapper) med størrelse og ændringstid (UTC, `null` hvis serveren ikke oplyser den). |
| `DownloadFileAsync(DownloadFileRequestDto request)` | Henter én fil til `app_files/FtpDownloads/<filnavn>` og returnerer den lokale sti og størrelse. Ligger hele filen der allerede, hentes intet. Ligger en del af den der, fortsættes derfra. |

## Lange overførsler
Eksporten er flere GB og tager op til et par timer, så `CreateClient()` afviger fra FluentFTP's standarder:
- **Genoptagelse på tværs af kørsler.** Eksportens filnavn indeholder dens tidsstempel, så en lokal fil med samme navn er samme fil eller starten af den. Har den serverens størrelse (`SIZE`), springes downloaden over. Er den mindre, fortsætter alle forsøg (op til 3) med `FtpLocalExists.Resume`. Er den større, eller kender serveren ikke størrelsen, slettes den, og downloaden starter forfra. En genstart eller en fejlet import koster derfor ikke en ny download.
- **`Noop = true`:** FluentFTP sender NOOP på kontrolforbindelsen efter 4:30 minutters stilhed, også under en overførsel. Uden det kan en firewall/NAT eller serverens egen timeout lukke den stille kontrolforbindelse, og overførslen fejler, typisk til allersidst, når svaret "226 Transfer complete" skal læses. `SocketKeepAlive` alene hjælper ikke, fordi Windows først sender TCP keepalive efter 2 timer.
- **`VerifyMethod = Size`** i stedet for FluentFTP's standard (checksum). Understøtter serveren hash-kommandoer, beder en checksum den hashe flere GB med 15 sekunders `ReadTimeout`, og en timeout tæller som fejlet verifikation og starter en ny download. Zip'ens indhold tjekkes alligevel med CRC-32, når den importeres.
- `DataConnectionReadTimeout` 120 s. Det er en *inaktivitets*-timeout, der nulstilles ved hver modtaget blok, ikke et loft over den samlede tid.
- `ConnectTimeout`/`DataConnectionConnectTimeout` 30 s.
- Fremdriften logges for hver 10 %, så en langsom eller hængende download kan ses i loggen.

## Fejl
Alle fejl kastes som `FtpException` med den statuskode, appen svarer med (`GlobalExceptionHandler` har en `case` til den). Oversættelsen sker ét sted, i `RunAsync`:

| Situation | Statuskode | Beskeden nævner |
|---|---|---|
| `Ftp:Host` er tom | 500 | `Ftp:Host` |
| Login afvist (`FtpAuthenticationException`) | 502 | `Ftp:Username` og `Ftp:Password` (aldrig værdierne) |
| TLS fejler (certifikat, FTPS ikke tilgængelig) | 502 | host, port og `Ftp:UseEncryption` |
| Timeout | 504 | host og port |
| Ingen forbindelse (`SocketException`, også inde i en `IOException`) | 502 | host, port, `Ftp:Host` og `Ftp:Port` |
| Filen eller mappen findes ikke (`FtpMissingObjectException`) | 404 | serverens svar |
| Andre FTP-fejl og en overførsel, der ikke kan verificeres | 502 | serverens svar |

Andre exceptions (fx en lokal diskfejl) oversættes ikke. Den oprindelige exception ligger i `InnerException`.

## Faldgruber
- Kalderen (`DmrIngestManager`) fanger alle fejl og gemmer `FtpException`'s besked i `DmrWorkerRuns.ErrorMessage`.
- Kald aldrig `DownloadFileAsync` fra et HTTP-request. Overførslen tager timer.
- Filer i `app_files/FtpDownloads/` er midlertidige og har ingen metadata-række. `DmrDatasetRepository.ImportAsync` sletter zip'en efter en vellykket import, eller hvis den er beskadiget.
- FTPS bruger FluentFTP's standard-certifikatvalidering.
