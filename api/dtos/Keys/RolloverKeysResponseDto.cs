namespace api.Dtos.Keys;

public class RolloverKeysResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>The new raw key. Shown only this once; the old key stopped working immediately.</summary>
    public string ApiKey { get; set; } = string.Empty;

    public string KeyPreview { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RolledOverAt { get; set; }
}
