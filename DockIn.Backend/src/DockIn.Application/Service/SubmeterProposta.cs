using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Mappers;
using DockIn.Application.Models;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class SubmeterProposta(ILicitacaoRepository repository, IAutorizacao autorizacao, TimeProvider relogio)
{
    public async Task<PropostaResultado> ExecutarAsync(SubmeterPropostaPedido pedido)
    {
        long licitadorId = autorizacao.ExigirLicitador();

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pedido.LicitacaoId);

        await using var transacao = await repository.IniciarAsync();

        var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(pedido.LicitacaoId)
                        ?? throw new NotFoundException("A licitação não existe.");
        // O prazo é avaliado só depois de adquirir o bloqueio, incluindo o tempo de espera.
        Proposta proposta;
        try
        {
            proposta = licitacao.ReceberProposta(licitadorId, pedido.ValorTotal,
                pedido.PrazoEntregaDias, relogio.GetUtcNow());
        }
        catch (DockIn.Domain.Exceptions.LicitacaoEncerradaException erro)
        {
            throw new ConflitoException(erro.Message, "LICITACAO_ENCERRADA", erro);
        }
        catch (DockIn.Domain.Exceptions.PrazoSubmissaoTerminadoException erro)
        {
            throw new ConflitoException(erro.Message, "PRAZO_TERMINADO", erro);
        }
        catch (ArgumentException erro)
        {
            throw new ErroAplicacaoException(TipoErroAplicacao.PedidoInvalido, erro.Message);
        }

        await transacao.AdicionarPropostaAsync(proposta);
        await transacao.ConfirmarAsync();

        return PropostaMapper.ParaResultado(proposta);
    }
}
