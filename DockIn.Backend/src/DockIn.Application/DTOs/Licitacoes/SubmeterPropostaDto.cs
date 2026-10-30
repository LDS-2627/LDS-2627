using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DockIn.Application.Dtos.Licitacoes;

public sealed class SubmeterPropostaDto
{
    [Required] public string ValorTotal { get; init; } = null!;

    [Required]
    [JsonNumberHandling(JsonNumberHandling.Strict)]
    public int? PrazoEntregaDias { get; init; }
}