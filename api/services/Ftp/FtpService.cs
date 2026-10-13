using api.Services.Ftp.Dtos.Files;
using api.Services.Ftp.Interfaces;
using FluentFTP;

namespace api.Services.Ftp;

/// <summary>
/// Motorstyrelsen's FTP export (light pattern: reads the <c>Ftp</c> section on every call). Each call opens
/// its own connection. Failures throw — the caller decides what a failed transfer means.
/// </summary>
public class FtpService(IConfiguration configuration, IHostEnvironment environment, ILogger<FtpService> logger) : IFtpService
{
    /// <summary>Attempts per download. Every attempt continues from what is already on disk.</summary>
    private const int MaxDownloadAttempts = 3;

    public async Task<List<FileDto>> ListFilesAsync(string remoteDirectory, CancellationToken cancellationToken = default)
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
    }

    public async Task<DownloadFileResponseDto> DownloadFileAsync(DownloadFileRequestDto request, CancellationToken cancellationToken = default)
    {
        var remotePath = ResolveRemotePath(request.RemotePath);
        var downloadDirectory = Path.Combine(environment.ContentRootPath, "app_files", "FtpDownloads");
        Directory.CreateDirectory(downloadDirectory);
        var localPath = Path.Combine(downloadDirectory, Path.GetFileName(remotePath));

        using var client = CreateClient();
        await client.Connect(cancellationToken);

        // The export's file name carries its timestamp, so a local file of the same name is this file or the start of
        // it. Finishing it instead of starting over means a restart or a failed import doesn't cost a new download.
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
            // Can't be shown to be the start of the remote file.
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
                    throw new IOException($"FTP download failed for '{remotePath}'.");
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
    }

    /// <summary>Logs each 10 % of a transfer once, so a slow or stalled download shows up in the log.</summary>
    private Progress<FtpProgress> CreateProgressLogger(string remotePath)
    {
        var gate = new Lock();
        var loggedTenth = -1;
        return new Progress<FtpProgress>(p =>
        {
            // Reports arrive on the thread pool, possibly out of order.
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
        var client = new AsyncFtpClient(
            section["Host"] ?? string.Empty,
            section["Username"] ?? string.Empty,
            section["Password"] ?? string.Empty,
            section.GetValue("Port", 21));

        if (section.GetValue("UseEncryption", false))
        {
            client.Config.EncryptionMode = FtpEncryptionMode.Explicit;
        }

        // Tuned for multi-GB, hours-long downloads — see Documents/Ftp.md.
        client.Config.ConnectTimeout = 30_000;
        client.Config.DataConnectionConnectTimeout = 30_000;
        client.Config.DataConnectionReadTimeout = 120_000;
        client.Config.SocketKeepAlive = true;
        client.Config.Noop = true;
        client.Config.VerifyMethod = FtpVerifyMethod.Size;
        client.Config.RetryAttempts = MaxDownloadAttempts;

        return client;
    }

    /// <summary>Resolves a path against <c>Ftp:RemoteBasePath</c> unless it is already absolute.</summary>
    private string ResolveRemotePath(string? path)
    {
        var basePath = configuration["Ftp:RemoteBasePath"] is { Length: > 0 } configured ? configured : "/";
        if (string.IsNullOrWhiteSpace(path))
        {
            return basePath;
        }

        return path.StartsWith('/') ? path : $"{basePath.TrimEnd('/')}/{path}";
    }
}
