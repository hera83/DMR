using System.Net;

namespace api.Services.Ftp;

public class FtpException(
    HttpStatusCode statusCode,
    string message,
    Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;
}
