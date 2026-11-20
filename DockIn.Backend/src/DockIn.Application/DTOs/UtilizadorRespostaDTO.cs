using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs;

public class UtilizadorRespostaDTO
{
    public string Id { get; set; } = "";
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public Perfil Perfil { get; set; }
    public bool Ativo { get; set; }
}
