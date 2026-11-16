using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs;

public class CriarUtilizadorDTO
{
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string PalavraPasse { get; set; } = "";
    public string? Perfil { get; set; }
}

public class EditarUtilizadorDTO
{
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
}

public class UtilizadorRespostaDTO
{
    public string Id { get; set; } = "";
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public Perfil Perfil { get; set; }
    public bool Ativo { get; set; }
}

public class PaginaUtilizadorDTO
{
    public List<UtilizadorRespostaDTO> Itens { get; set; } = [];
    public int NumeroPagina { get; set; }
    public int TamanhoPagina { get; set; }
    public string Total { get; set; } = "0";
}