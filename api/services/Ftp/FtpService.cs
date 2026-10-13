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
    /// <summary>Attempts per download. Retries resume from the partial file instead of starting over.</summary>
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

        var existsMode = FtpLocalExists.Overwrite;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var status = await client.DownloadFile(localPath, remotePath, existsMode, FtpVerify.Retry, token: cancellationToken);
                if (status == FtpStatus.Failed)
                {
                    throw new IOException($"FTP download failed for '{remotePath}'.");
                }
                break;
            }
            catch (Exception ex) when (attempt < MaxDownloadAttempts && ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "FTP download attempt {Attempt}/{MaxAttempts} failed for {RemotePath}, retrying with resume",
                    attempt, MaxDownloadAttempts, remotePath);
                existsMode = FtpLocalExists.Resume;
            }
        }

        return new DownloadFileResponseDto
        {
            LocalPath = localPath,
            SizeBytes = new FileInfo(localPath).Length
        };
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
