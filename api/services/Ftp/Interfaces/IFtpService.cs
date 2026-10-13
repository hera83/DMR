using api.Services.Ftp.Dtos.Files;

namespace api.Services.Ftp.Interfaces;

public interface IFtpService
{
    Task<List<FileDto>> ListFilesAsync(string remoteDirectory, CancellationToken cancellationToken = default);
    Task<DownloadFileResponseDto> DownloadFileAsync(DownloadFileRequestDto request, CancellationToken cancellationToken = default);
}
