using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Auth;

public sealed class LoginRequest
{
    [Required][EmailAddress] public string Email { get; set; } = string.Empty;

    [Required] public string PalavraPasse { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(Web|Mobile)$")]
    public string Plataforma { get; set; } = string.Empty;
}
