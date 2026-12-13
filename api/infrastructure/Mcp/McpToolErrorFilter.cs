using System.Text.Json;
using api.Services.Ftp;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace api.Infrastructure.Mcp;

/// <summary>MCP-delens GlobalExceptionHandler: oversætter exceptions fra tools til fejlresultater og logger de uventede.</summary>
public static class McpToolErrorFilter
{
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Handle(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (context, cancellationToken) =>
        {
            try
            {
                return await next(context, cancellationToken);
            }
            catch (McpException exception) when (exception is not McpProtocolException)
            {
                // Forventede fejl fra McpErrors. Teksten er færdig, og de logges ikke (som NotFound() i API'et).
                return McpErrors.ToResult(exception.Message);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (exception is not McpProtocolException)
            {
                var services = context.Services!;
                var (statusCode, detail) = exception switch
                {
                    // Argumenterne passer ikke til inputSchema (forkert type eller manglende parameter).
                    JsonException or ArgumentException { ParamName: "arguments" } =>
                        (StatusCodes.Status400BadRequest, $"Argumenterne passer ikke til tool'ets inputSchema. {exception.Message}"),
                    // Én linje pr. service med egen exception, samme som i GlobalExceptionHandler:
                    FtpException ex => ((int)ex.StatusCode, ex.Message),
                    _ => (StatusCodes.Status500InternalServerError,
                        services.GetRequiredService<IHostEnvironment>().IsDevelopment() ? exception.Message : "Der opstod en uventet fejl.")
                };

                services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(McpToolErrorFilter))
                    .Log(statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
                        exception, "Unhandled exception in MCP tool {Tool}", context.Params?.Name);

                return McpErrors.ToResult(statusCode, detail);
            }
        };
}
