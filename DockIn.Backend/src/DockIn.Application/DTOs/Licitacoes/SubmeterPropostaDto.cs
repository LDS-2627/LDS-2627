using System.ComponentModel.DataAnnotations;

namespace DockIn.Application.Dtos.Licitacoes;

public sealed class SubmeterPropostaDto
{
    [Required] public decimal? ValorTotal { get; init; }

    [Required]
    public int? PrazoEntregaDias { get; init; }
}
