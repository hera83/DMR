namespace api.Infrastructure.Authentication;

public static class AuthorizationPolicies
{
    /// <summary>Only the master key from <c>ApiKeys:MasterKey</c>. Used for admin endpoints.</summary>
    public const string MasterKeyOnly = "MasterKeyOnly";
}
