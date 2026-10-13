namespace api.Services.Ftp.Dtos.Files;

public class DownloadFileResponseDto
{
    /// <summary>Absolute path of the downloaded file in <c>app_files/FtpDownloads/</c>.</summary>
    public string LocalPath { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
}
