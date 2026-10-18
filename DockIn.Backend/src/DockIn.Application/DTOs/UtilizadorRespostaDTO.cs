using System.ComponentModel.DataAnnotations;
using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs;

public class CriarUtilizadorDTO
{
    [Required, StringLength(100)] public string Nome { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [Required, StringLength(100)] public string PalavraPasse { get; set; } = "";
    [Required] public Perfil? Perfil { get; set; }
}

public class EditarUtilizadorDTO
{
    [Required, StringLength(100)] public string Nome { get; set; } = "";

    [Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";
}

public class AlterarEstadoDTO
{
    [Required] public bool? Ativo { get; set; }
}

public class AlterarPerfilDTO
{
    [Required] public Perfil? Perfil { get; set; }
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