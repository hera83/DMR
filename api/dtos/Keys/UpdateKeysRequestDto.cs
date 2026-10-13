using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Keys;

public class UpdateKeysRequestDto
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string ContactInfo { get; set; } = string.Empty;

    /// <summary>False blocks the key without deleting it.</summary>
    public bool IsActive { get; set; } = true;

    public DateTime? ExpiresAt { get; set; }
}
