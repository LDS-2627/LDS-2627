using DockIn.Application.DTOs.Licitacoes;
using DockIn.Application.Models;

namespace DockIn.Api.Contratos.Licitacoes;

public static class LicitacoesMapeamento
{
    public static CriarLicitacaoDTO ParaEntrada(this CriarLicitacaoRequest pedido)
    {
        return new CriarLicitacaoDTO(pedido.ArtigoId, pedido.QuantidadePretendida, pedido.PrazoSubmissao);
    }

    public static EncerrarLicitacaoDTO ParaEntrada(this EncerrarLicitacaoRequest pedido)
    {
        return new EncerrarLicitacaoDTO(pedido.Justificacao, pedido.PropostaSelecionadaId);
    }

    public static FiltrarHistoricoConsultas ParaFiltro(this HistoricoLicitacoesRequest pedido)
    {
        return new FiltrarHistoricoConsultas(pedido.pagina, pedido.tamanho);
    }

    // Os obrigatórios são garantidos pelo [Required]; se faltarem, o 0 é recusado pelo service.
    public static SubmeterPropostaPedido ParaEntrada(this SubmeterPropostaRequest pedido, long licitacaoId)
    {
        return new SubmeterPropostaPedido(licitacaoId, pedido.ValorTotal.GetValueOrDefault(),
            pedido.PrazoEntregaDias.GetValueOrDefault());
    }
}
