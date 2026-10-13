namespace api.Dtos.Keys;

public class CreateKeysResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;

    /// <summary>The raw key. Shown only this once — only its hash is stored.</summary>
    public string ApiKey { get; set; } = string.Empty;

    public string KeyPreview { get; set; } = string.Empty;
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
