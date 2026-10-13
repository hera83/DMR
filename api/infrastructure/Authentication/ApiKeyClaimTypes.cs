namespace api.Infrastructure.Authentication;

public static class ApiKeyClaimTypes
{
    /// <summary>"master" or "standard".</summary>
    public const string KeyType = "key_type";

    /// <summary>The <c>ApiKeys</c> row id (a Guid). Only set for standard keys.</summary>
    public const string KeyId = "key_id";

    public const string MasterKeyType = "master";
    public const string StandardKeyType = "standard";
}
