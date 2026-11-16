using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Licitacoes;

public sealed class SubmeterPropostaRequest
{
    [Required] public decimal? ValorTotal { get; init; }

    [Required] public int? PrazoEntregaDias { get; init; }
}
