using Microsoft.AspNetCore.WebUtilities;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;

namespace api.Infrastructure.Mcp;

/// <summary>Tool-fejl: et CallToolResult med isError i JSON-RPC-svaret, aldrig en HTTP-fejl. Teksten starter med den statuskode, API'et ville svare med, så modellen kan se, hvilken slags fejl det er.</summary>
public static class McpErrors
{
    public static McpException BadRequest(string detail) => Create(StatusCodes.Status400BadRequest, detail);

    public static McpException NotFound(string detail) => Create(StatusCodes.Status404NotFound, detail);

    public static McpException Conflict(string detail) => Create(StatusCodes.Status409Conflict, detail);

    public static McpException Create(int statusCode, string detail) => new(Format(statusCode, detail));

    public static CallToolResult ToResult(int statusCode, string detail) => ToResult(Format(statusCode, detail));

    public static CallToolResult ToResult(string text) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = text }]
    };

    private static string Format(int statusCode, string detail) =>
        $"{statusCode} {ReasonPhrases.GetReasonPhrase(statusCode)}: {detail}";
}
