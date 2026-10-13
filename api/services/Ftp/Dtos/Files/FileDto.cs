namespace api.Services.Ftp.Dtos.Files;

/// <summary>One entry (file or directory) in a remote FTP directory.</summary>
public class FileDto
{
    public string Name { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public bool IsDirectory { get; set; }
    public long SizeBytes { get; set; }

    /// <summary>Last-modified time (UTC) reported by the server. Null if the server did not report one.</summary>
    public DateTime? ModifiedAt { get; set; }
}
