namespace api.Services.Ftp.Dtos.Files;

public class DownloadFileRequestDto
{
    /// <summary>Relative to <c>Ftp:RemoteBasePath</c> unless it starts with "/".</summary>
    public string RemotePath { get; set; } = string.Empty;
}
