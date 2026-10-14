using DockIn.Domain.Enums;

namespace Application.DTOs;

public class UtilizadorRespostaDTO
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Perfil Perfil { get; set; }
    public bool Ativo { get; set; }
}