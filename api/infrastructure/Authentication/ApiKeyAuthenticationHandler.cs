using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace api.Infrastructure.Authentication;

public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    IConfiguration configuration,
    IApiKeyRepository apiKeyRepository,
    IProblemDetailsService problemDetailsService) : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, loggerFactory, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var providedKey = Request.Headers[ApiKeyAuthenticationOptions.HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(providedKey))
        {
            return AuthenticateResult.NoResult();
        }

        var providedHash = ApiKeyGenerator.Hash(providedKey);

        // 1. Master-nøglen. Begge sider hashes, så FixedTimeEquals altid sammenligner lige lange værdier.
        var masterKey = configuration["ApiKeys:MasterKey"];
        if (!string.IsNullOrWhiteSpace(masterKey) &&
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(providedHash), Encoding.ASCII.GetBytes(ApiKeyGenerator.Hash(masterKey))))
        {
            return Success(new Claim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Master));
        }

        // 2. Standard-nøgler i tabellen ApiKeys.
        var apiKey = await apiKeyRepository.GetValidByHashAsync(providedHash, Context.RequestAborted);
        if (apiKey is null)
        {
            return AuthenticateResult.Fail("Ugyldig API-nøgle.");
        }

        return Success(
            new Claim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Standard),
            new Claim(ApiKeyClaimTypes.KeyId, apiKey.Id.ToString()));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status401Unauthorized, "API-nøgle mangler eller er ugyldig",
            $"Send en gyldig nøgle i headeren {ApiKeyAuthenticationOptions.HeaderName}.");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status403Forbidden, "Ingen adgang",
            "API-nøglen har ikke rettighed til dette endpoint.");

    private AuthenticateResult Success(params Claim[] claims)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    private async Task WriteProblemAsync(int statusCode, string title, string detail)
    {
        Response.StatusCode = statusCode;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = Context,
            ProblemDetails = new ProblemDetails { Status = statusCode, Title = title, Detail = detail }
        });
    }
}
