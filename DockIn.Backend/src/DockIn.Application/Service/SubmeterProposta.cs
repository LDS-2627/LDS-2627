using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;

namespace DockIn.Application.Service;

public sealed class SubmeterProposta(ILicitacaoRepository repository, IAutorizacao autorizacao, TimeProvider relogio)
{
    public async Task<PropostaResultado> ExecutarAsync(SubmeterPropostaPedido pedido, IdentidadeUtilizador identidade)
    {
        await autorizacao.ExigirAsync(identidade, OperacaoAutorizada.SubmeterProposta, pedido.LicitacaoId);

        if (pedido.LicitacaoId <= 0) throw new ArgumentOutOfRangeException(nameof(pedido.LicitacaoId));

        await using var transacao = await repository.IniciarAsync();

        var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(pedido.LicitacaoId)
                        ?? throw new DockIn.Application.Exceptions.NotFoundException("A licitação não existe.");
        // O prazo é avaliado só depois de adquirir o bloqueio, incluindo o tempo de espera.
        var proposta = licitacao.ReceberProposta(identidade.UtilizadorId, pedido.ValorTotal,
            pedido.PrazoEntregaDias, relogio.GetUtcNow());

        await transacao.AdicionarPropostaAsync(proposta);
        await transacao.ConfirmarAsync();

        return DockIn.Application.Mappers.PropostaMapper.ParaResultado(proposta);
    }
}