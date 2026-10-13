# Ftp (service)

**Formål:** Lister og henter filer fra Motorstyrelsens FTP-server, hvor DMR-eksporten (`ESStatistikListeModtag`) lægges.
**Brug det når:** noget skal hentes fra FTP-serveren.
**Brug det ikke til:** at udpakke eller importere eksporten (det er `repositories/DmrDatasets`).
**Eksternt system og konfiguration:** FTP/FTPS via [FluentFTP](https://github.com/robinrodricks/FluentFTP) (MIT). Light pattern: sektionen `Ftp` (`Host`, `Port`, `Username`, `Password`, `UseEncryption`, `RemoteBasePath`) læses ved hvert kald. `Username`/`Password` er secrets.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ListFilesAsync(string remoteDirectory)` | Indholdet af en mappe (filer og undermapper) med størrelse og ændringstid (UTC, `null` hvis serveren ikke oplyser den). |
| `DownloadFileAsync(DownloadFileRequestDto request)` | Henter én fil til `app_files/FtpDownloads/<filnavn>` (overskriver) og returnerer den lokale sti og størrelse. |

## Lange overførsler
Eksporten er flere GB og tager op til et par timer, så `CreateClient()` afviger fra FluentFTP's standarder:
- `DataConnectionReadTimeout` 120 s. Det er en *inaktivitets*-timeout, der nulstilles ved hver modtaget blok, ikke et loft over den samlede tid.
- `SocketKeepAlive`, så en stille men levende forbindelse ikke lukkes af en NAT/firewall.
- `ConnectTimeout`/`DataConnectionConnectTimeout` 30 s.
- **Genoptagelse:** fejler et forsøg, så bruger de næste (op til 3 i alt) `FtpLocalExists.Resume` og fortsætter fra den delvise fil i stedet for at starte forfra. `FtpVerify.Retry` gentager også ved fejlet størrelsestjek.

## Faldgruber
- Fejl kastes som exceptions (forbindelse, login, fejlet overførsel). Kalderen (`DmrIngestManager`) fanger dem og logger kørslen som fejlet.
- Kald aldrig `DownloadFileAsync` fra et HTTP-request. Overførslen tager timer.
- Filer i `app_files/FtpDownloads/` er midlertidige og har ingen metadata-række. `DmrDatasetRepository.ImportAsync` sletter zip'en efter en vellykket import.
- FTPS bruger FluentFTP's standard-certifikatvalidering.
