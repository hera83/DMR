using System.Security.Cryptography;
using System.Text;

namespace api.Infrastructure.Authentication;

public static class ApiKeyGenerator
{
    private const string Prefix = "ak_";
    private const int PreviewLength = 12;

    /// <summary>A new raw key: "ak_" + 64 hex characters (32 random bytes).</summary>
    public static string GenerateKey() =>
        Prefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    /// <summary>SHA-256 of the raw key as lowercase hex — the only form that is stored.</summary>
    public static string Hash(string rawKey) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey)));

    /// <summary>The first 12 characters + "…", for recognising a key in listings.</summary>
    public static string Preview(string rawKey) =>
        rawKey[..Math.Min(PreviewLength, rawKey.Length)] + "…";
}
