using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace api.Infrastructure.Authentication;

/// <summary>
/// Authenticates the <c>x-api-key</c> header: first against the master key (<c>ApiKeys:MasterKey</c>), then
/// against the <c>ApiKeys</c> table by SHA-256 hash. 401/403 are written as ProblemDetails.
/// </summary>
public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration,
    IApiKeyRepository apiKeyRepository,
    IProblemDetailsService problemDetailsService)
    : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyAuthenticationOptions.HeaderName, out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        var rawKey = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            return AuthenticateResult.NoResult();
        }

        if (IsMasterKey(rawKey))
        {
            return Success(new Claim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.MasterKeyType));
        }

        var apiKey = await apiKeyRepository.GetValidByHashAsync(ApiKeyGenerator.Hash(rawKey), Context.RequestAborted);
        if (apiKey is null)
        {
            return AuthenticateResult.Fail("Invalid API key.");
        }

        return Success(
            new Claim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.StandardKeyType),
            new Claim(ApiKeyClaimTypes.KeyId, apiKey.Id.ToString()));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status401Unauthorized, $"Missing or invalid API key. Send it in the '{ApiKeyAuthenticationOptions.HeaderName}' header.");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status403Forbidden, "This API key is not allowed to call this endpoint.");

    /// <summary>Constant-time comparison. An empty <c>ApiKeys:MasterKey</c> disables the master key.</summary>
    private bool IsMasterKey(string rawKey)
    {
        var masterKey = configuration["ApiKeys:MasterKey"];
        if (string.IsNullOrEmpty(masterKey))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(masterKey), Encoding.UTF8.GetBytes(rawKey));
    }

    private AuthenticateResult Success(params Claim[] claims)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    private async Task WriteProblemAsync(int statusCode, string detail)
    {
        Response.StatusCode = statusCode;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = Context,
            ProblemDetails = new ProblemDetails { Status = statusCode, Detail = detail }
        });
    }
}
