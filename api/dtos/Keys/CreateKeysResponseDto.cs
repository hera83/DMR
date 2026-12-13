using System.ComponentModel;

namespace api.Dtos.Keys;

[Description("Den nye nøgle med den rå værdi i key. Den rå værdi vises kun her.")]
public class CreateKeysResponseDto
{
    [Description("Nøglens id (GUID). Bruges i keys_get_by_id, keys_update, keys_delete og keys_rollover.")]
    public Guid Id { get; set; }

    [Description("Hvem eller hvad nøglen er til, fx n8n-integration.")]
    public string Name { get; set; } = string.Empty;

    [Description("Den rå API-nøgle (ak_ + 64 hex-tegn), som sendes i headeren x-api-key. Vises kun i dette svar og gemmes aldrig. Giv den direkte til modtageren.")]
    public string Key { get; set; } = string.Empty;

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

    [Description("Hvornår nøglen blev oprettet (UTC).")]
    public DateTime CreatedAt { get; set; }
}
