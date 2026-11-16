using System.ComponentModel.DataAnnotations;

namespace DockIn.Api.Contratos.Licitacoes;

public sealed record CriarLicitacaoRequest(
    long ArtigoId,
    decimal QuantidadePretendida,
    DateTimeOffset PrazoSubmissao);

public sealed record EncerrarLicitacaoRequest(
    string Justificacao,
    long? PropostaSelecionadaId = null);

// Os nomes dos parâmetros são os da query string (?pagina=&tamanho=).
public sealed record HistoricoLicitacoesRequest(
    int pagina = 1,
    int tamanho = 30);

public sealed class SubmeterPropostaRequest
{
    [Required] public decimal? ValorTotal { get; init; }

    [Required] public int? PrazoEntregaDias { get; init; }
}
