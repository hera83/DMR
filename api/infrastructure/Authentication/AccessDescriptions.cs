namespace api.Infrastructure.Authentication;

/// <summary>Teksten i linjen "Adgang: …" i Swagger UI og MCP-delen. Én tekst pr. sæt af policies.</summary>
public static class AccessDescriptions
{
    /// <summary>Endpoints med [AllowAnonymous]. Findes kun i API'et, for /mcp kræver altid en nøgle.</summary>
    public const string Anonymous = "Alle, også uden nøgle.";

    // Nøglen er policy-navnene sorteret ordinalt og adskilt af ", ". "" er endpoints uden policy.
    private static readonly Dictionary<string, string> Texts = new()
    {
        [""] = "Alle nøgler (master-nøglen og udstedte nøgler).",
        [AuthorizationPolicies.MasterKeyOnly] = "Kun master-nøglen."
    };

    /// <summary>Teksten for de policies, der skal være opfyldt, eller null, hvis der ikke er nogen tekst.</summary>
    public static string? For(IEnumerable<string> policies) =>
        Texts.GetValueOrDefault(string.Join(", ", policies.Distinct().Order(StringComparer.Ordinal)));
}
