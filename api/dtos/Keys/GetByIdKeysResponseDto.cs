using System.ComponentModel;

namespace api.Dtos.Keys;

[Description("En udstedt API-nøgle uden den rå værdi.")]
public class GetByIdKeysResponseDto
{
    [Description("Nøglens id (GUID). Bruges i keys_get_by_id, keys_update, keys_delete og keys_rollover.")]
    public Guid Id { get; set; }

    [Description("Hvem eller hvad nøglen er til, fx n8n-integration.")]
    public string Name { get; set; } = string.Empty;

    [Description("De første 12 tegn af nøglen + …, så nøglen kan genkendes uden at vise den.")]
    public string KeyPreview { get; set; } = string.Empty;

    [Description("Om nøglen virker. false betyder, at nøglen er spærret.")]
    public bool IsActive { get; set; }

    [Description("Hvem der skal kontaktes om nøglen, fx ved rollover eller misbrug. Valgfri.")]
    public string? ContactName { get; set; }

    [Description("Fri note om nøglen og kontakten. Valgfri.")]
    public string? ContactNote { get; set; }

    [Description("Hvornår nøglen udløber (UTC, ISO 8601). null betyder, at den aldrig udløber.")]
    public DateTime? ExpiresAt { get; set; }

    [Description("Hvornår nøglen sidst fik en ny værdi (UTC). null, hvis den aldrig er rullet over.")]
    public DateTime? RolledOverAt { get; set; }

    [Description("Hvornår nøglen blev oprettet (UTC).")]
    public DateTime CreatedAt { get; set; }

    [Description("Hvornår nøglen sidst blev ændret (UTC).")]
    public DateTime UpdatedAt { get; set; }
}
