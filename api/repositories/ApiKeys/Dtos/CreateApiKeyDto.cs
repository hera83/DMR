namespace api.Repositories.ApiKeys.Dtos;

public class CreateApiKeyDto
{
    public string Name { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public DateTime? ExpiresAt { get; set; }
}
