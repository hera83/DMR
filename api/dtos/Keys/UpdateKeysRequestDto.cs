using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Keys;

[Description("Alle felter på nøglen. Overskriver de nuværende værdier, også felter der udelades.")]
public class UpdateKeysRequestDto
{
    [Description("Hvem eller hvad nøglen er til. Påkrævet, højst 200 tegn.")]
    [Required(ErrorMessage = "Skriv et navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    public string Name { get; set; } = string.Empty;

    [Description("false spærrer nøglen med det samme uden at slette den. true slår den til igen.")]
    public bool IsActive { get; set; } = true;

    [Description("Hvem der skal kontaktes om nøglen. Valgfri, højst 200 tegn.")]
    [StringLength(200, ErrorMessage = "Kontaktnavnet må højst være {1} tegn.")]
    public string? ContactName { get; set; }

    [Description("Fri note om nøglen og kontakten. Valgfri, højst 1000 tegn.")]
    [StringLength(1000, ErrorMessage = "Noten må højst være {1} tegn.")]
    public string? ContactNote { get; set; }

    [Description("Hvornår nøglen udløber (UTC, ISO 8601). null betyder, at den aldrig udløber.")]
    public DateTime? ExpiresAt { get; set; }
}
