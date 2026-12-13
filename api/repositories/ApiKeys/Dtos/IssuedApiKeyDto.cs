namespace api.Repositories.ApiKeys.Dtos;

/// <summary>En nøgle og dens rå værdi. Returneres kun af CreateAsync og RolloverAsync. Den rå værdi gemmes aldrig.</summary>
public class IssuedApiKeyDto
{
    public ApiKeyDto ApiKey { get; set; } = new();
    public string RawKey { get; set; } = string.Empty;
}
