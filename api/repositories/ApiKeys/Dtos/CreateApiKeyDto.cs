namespace api.Repositories.ApiKeys.Dtos;

public class CreateApiKeyDto
{
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
