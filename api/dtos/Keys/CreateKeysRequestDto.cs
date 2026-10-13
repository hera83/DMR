using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Keys;

public class CreateKeysRequestDto
{
    /// <summary>Who/what the key is for, e.g. "n8n integration".</summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Who to contact if the key needs to be rotated or is misbehaving.</summary>
    [StringLength(200)]
    public string ContactInfo { get; set; } = string.Empty;

    /// <summary>Leave empty for a key that never expires.</summary>
    public DateTime? ExpiresAt { get; set; }
}
