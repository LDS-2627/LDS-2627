namespace DockIn.Application.DTOs;

public class CriarUtilizadorDTO
{
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string PalavraPasse { get; set; } = "";
    public string? Perfil { get; set; }
}
