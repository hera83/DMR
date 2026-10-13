namespace api.Data.Models;

/// <summary>
/// One issued API key. Only <see cref="KeyHash"/> (SHA-256 of the raw key) and <see cref="KeyPreview"/> are
/// stored — the raw key is shown once in the create/rollover response and then discarded.
/// </summary>
public class ApiKey : EntityBase
{
    /// <summary>Label for who/what the key is for, e.g. "n8n integration".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Who to contact if the key needs to be rotated or is misbehaving.</summary>
    public string ContactInfo { get; set; } = string.Empty;

    public string KeyHash { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RolledOverAt { get; set; }
}
