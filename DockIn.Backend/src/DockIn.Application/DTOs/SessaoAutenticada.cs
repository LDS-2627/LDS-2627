namespace DockIn.Application.DTOs;

public class SessaoAutenticada
{
    public long UtilizadorId { get; set; }
    public string Perfil { get; set; } = string.Empty;
    public string Plataforma { get; set; } = string.Empty;
}
