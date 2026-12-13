using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using api.Services.Ftp.Dtos.Files;
using api.Services.Ftp.Interfaces;
using FluentFTP;
using FluentFTP.Exceptions;
using FluentFtpException = FluentFTP.Exceptions.FtpException;

namespace api.Services.Ftp;

/// <summary>
/// Motorstyrelsens FTP-eksport (light pattern uden HTTP: sektionen <c>Ftp</c> læses ved hvert kald). Hvert kald åbner
/// sin egen forbindelse. Fejl kastes som <see cref="FtpException"/> med en statuskode (services.md regel 14-15).
/// </summary>
public class FtpService(IConfiguration configuration, IHostEnvironment environment, ILogger<FtpService> logger) : IFtpService
{
    /// <summary>Forsøg pr. download. Hvert forsøg fortsætter fra det, der allerede ligger på disken.</summary>
    private const int MaxDownloadAttempts = 3;

    public Task<List<FileDto>> ListFilesAsync(string remoteDirectory, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            using var client = CreateClient();
            await client.Connect(cancellationToken);

            var listing = await client.GetListing(ResolveRemotePath(remoteDirectory), cancellationToken);
            return listing.Select(item => new FileDto
            {
                Name = item.Name,
                FullPath = item.FullName,
                IsDirectory = item.Type == FtpObjectType.Directory,
                SizeBytes = item.Size,
                ModifiedAt = item.Modified == DateTime.MinValue ? null : item.Modified.ToUniversalTime()
            }).ToList();
        }, cancellationToken);

    public Task<DownloadFileResponseDto> DownloadFileAsync(DownloadFileRequestDto request, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            var remotePath = ResolveRemotePath(request.RemotePath);
            var downloadDirectory = Path.Combine(environment.ContentRootPath, "app_files", "FtpDownloads");
            Directory.CreateDirectory(downloadDirectory);
            var localPath = Path.Combine(downloadDirectory, Path.GetFileName(remotePath));

            using var client = CreateClient();
            await client.Connect(cancellationToken);

            // Eksportens filnavn indeholder dens tidsstempel, så en lokal fil med samme navn er denne fil eller starten af den.
            // Gør den færdig i stedet for at starte forfra, så en genstart eller en fejlet import ikke koster en ny download.
            var remoteSize = await client.GetFileSize(remotePath, -1, cancellationToken);
            var localSize = File.Exists(localPath) ? new FileInfo(localPath).Length : 0;
            if (remoteSize > 0 && localSize == remoteSize)
            {
                logger.LogInformation("FTP download of {RemotePath} skipped: the complete file ({SizeBytes} bytes) is already on disk.",
                    remotePath, localSize);
                return new DownloadFileResponseDto { LocalPath = localPath, SizeBytes = localSize };
            }

            if (localSize > 0 && (remoteSize <= 0 || localSize > remoteSize))
            {
                // Kan ikke vises at være starten af filen på serveren.
                File.Delete(localPath);
            }
            else if (localSize > 0)
            {
                logger.LogInformation("FTP download of {RemotePath}: resuming at {LocalSize} of {RemoteSize} bytes.", remotePath, localSize, remoteSize);
            }

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    var status = await client.DownloadFile(localPath, remotePath, FtpLocalExists.Resume, FtpVerify.Retry,
                        CreateProgressLogger(remotePath), cancellationToken);
                    if (status == FtpStatus.Failed)
                    {
                        throw new FtpException(HttpStatusCode.BadGateway,
                            $"FTP-serveren afsluttede ikke overførslen af '{remotePath}', og filen kunne ikke verificeres på størrelse.");
                    }
                    break;
                }
                catch (Exception ex) when (attempt < MaxDownloadAttempts && !cancellationToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "FTP download attempt {Attempt}/{MaxAttempts} failed for {RemotePath}, retrying with resume",
                        attempt, MaxDownloadAttempts, remotePath);
                }
            }

            return new DownloadFileResponseDto
            {
                LocalPath = localPath,
                SizeBytes = new FileInfo(localPath).Length
            };
        }, cancellationToken);

    /// <summary>Logger hver 10 % af en overførsel én gang, så en langsom eller hængende download kan ses i loggen.</summary>
    private Progress<FtpProgress> CreateProgressLogger(string remotePath)
    {
        var gate = new Lock();
        var loggedTenth = -1;
        return new Progress<FtpProgress>(p =>
        {
            // Rapporterne kommer på thread pool'en, måske i forkert rækkefølge.
            var tenth = (int)(p.Progress / 10);
            lock (gate)
            {
                if (p.Progress < 0 || tenth <= loggedTenth)
                {
                    return;
                }
                loggedTenth = tenth;
            }

            logger.LogInformation("FTP download of {RemotePath}: {Percent:F0} % ({TransferredBytes} bytes, {SpeedKiBps:F0} KiB/s).",
                remotePath, p.Progress, p.TransferredBytes, p.TransferSpeed / 1024);
        });
    }

    private AsyncFtpClient CreateClient()
    {
        var section = configuration.GetSection("Ftp");
        var host = section["Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            throw new FtpException(HttpStatusCode.InternalServerError, "Ftp:Host er ikke sat.");
        }

        var client = new AsyncFtpClient(
            host,
            section["Username"] ?? string.Empty,
            section["Password"] ?? string.Empty,
            section.GetValue("Port", 21));

        if (section.GetValue("UseEncryption", false))
        {
            client.Config.EncryptionMode = FtpEncryptionMode.Explicit;
        }

        // Tilpasset downloads på flere GB, der tager timer. Se Documents/Ftp.md.
        client.Config.ConnectTimeout = 30_000;
        client.Config.DataConnectionConnectTimeout = 30_000;
        client.Config.DataConnectionReadTimeout = 120_000;
        client.Config.SocketKeepAlive = true;
        client.Config.Noop = true;
        client.Config.VerifyMethod = FtpVerifyMethod.Size;
        client.Config.RetryAttempts = MaxDownloadAttempts;

        return client;
    }

    /// <summary>Lægger en sti oven på <c>Ftp:RemoteBasePath</c>, medmindre den allerede er absolut.</summary>
    private string ResolveRemotePath(string? path)
    {
        var basePath = configuration["Ftp:RemoteBasePath"] is { Length: > 0 } configured ? configured : "/";
        if (string.IsNullOrWhiteSpace(path))
        {
            return basePath;
        }

        return path.StartsWith('/') ? path : $"{basePath.TrimEnd('/')}/{path}";
    }

    // Alle public metoder går herigennem, så FluentFTP's og netværkets exceptions oversættes ét sted (services.md regel 15).
    private async Task<T> RunAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        try
        {
            return await action();
        }
        catch (FtpException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (FtpAuthenticationException ex)
        {
            throw new FtpException(HttpStatusCode.BadGateway,
                $"FTP-serveren afviste login (Ftp:Username og Ftp:Password). Svar: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is FtpInvalidCertificateException or FtpSecurityNotAvailableException or AuthenticationException)
        {
            throw new FtpException(HttpStatusCode.BadGateway,
                $"TLS-forhandlingen med FTP-serveren {Endpoint()} fejlede (Ftp:UseEncryption): {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            throw new FtpException(HttpStatusCode.GatewayTimeout,
                $"FTP-serveren {Endpoint()} svarede ikke i tide: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is SocketException or IOException { InnerException: SocketException })
        {
            throw new FtpException(HttpStatusCode.BadGateway,
                $"Kunne ikke forbinde til FTP-serveren {Endpoint()} (Ftp:Host og Ftp:Port): {ex.Message}", ex);
        }
        catch (FtpMissingObjectException ex)
        {
            throw new FtpException(HttpStatusCode.NotFound, $"Findes ikke på FTP-serveren: {ex.Message}", ex);
        }
        catch (FluentFtpException ex)
        {
            // Protokol- og serverfejl (fx FtpCommandException med serverens svarkode).
            throw new FtpException(HttpStatusCode.BadGateway, $"FTP-serveren svarede med en fejl: {ex.Message}", ex);
        }
    }

    private string Endpoint() => $"{configuration["Ftp:Host"]}:{configuration.GetValue("Ftp:Port", 21)}";
}
