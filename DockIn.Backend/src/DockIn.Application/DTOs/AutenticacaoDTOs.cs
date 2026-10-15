using System.ComponentModel.DataAnnotations;

namespace DockIn.Application.DTOs;

public class LoginDTO
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PalavraPasse { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(Web|Mobile)$")]
    public string Plataforma { get; set; } = string.Empty;
}

public class SessaoRespostaDTO
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public DateTime ExpiraEm { get; set; }
    public UtilizadorAutenticadoDTO Utilizador { get; set; } = new UtilizadorAutenticadoDTO();
}

public class UtilizadorAutenticadoDTO
{
    public string Id { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Perfil { get; set; } = string.Empty;
    public bool Ativo { get; set; }
}

public class TokenGerado
{
    public string Id { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public DateTimeOffset ExpiraEm { get; set; }
}

public class SessaoAutenticada
{
    public long UtilizadorId { get; set; }
    public string Perfil { get; set; } = string.Empty;
    public string Plataforma { get; set; } = string.Empty;
}
