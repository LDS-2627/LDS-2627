using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Mappers;
using DockIn.Application.Models;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class LicitacaoService : ILicitacaoService
{
    private readonly ILicitacaoRepository _repository;
    private readonly IAutorizacao _autorizacao;
    private readonly TimeProvider _relogio;

    public LicitacaoService(
        ILicitacaoRepository repository,
        IAutorizacao autorizacao,
        TimeProvider? relogio = null)
    {
        _repository = repository
                      ?? throw new ArgumentNullException(nameof(repository));

        _autorizacao = autorizacao
                       ?? throw new ArgumentNullException(nameof(autorizacao));

        _relogio = relogio ?? TimeProvider.System;
    }

    public async Task<Pagina<LicitacaoPublica>> ConsultarHistoricoAsync(FiltrarHistoricoConsultas filtro)
    {
        _autorizacao.ExigirGestaoLicitacoes();

        if (filtro is null || filtro.pagina <= 0 || filtro.tamanho <= 0 || filtro.tamanho > 100)
        {
            throw new PedidoInvalidoException("Rever parâmetros de filtragem.");
        }

        return await _repository.HistoricoLicitacoes(EstadoLicitacao.Encerrado, filtro.pagina, filtro.tamanho);
    }

    public Task<Pagina<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina = 1, int tamanhoPagina = 30)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numeroPagina, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(tamanhoPagina, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tamanhoPagina, 100);

        return _repository.ConsultarAbertasAsync(numeroPagina, tamanhoPagina);
    }

    public async Task<Pagina<LicitacaoDTO>> ConsultarAbertasGestorAsync(int numeroPagina = 1, int tamanhoPagina = 30)
    {
        _autorizacao.ExigirGestaoLicitacoes();

        if (numeroPagina < 1 || tamanhoPagina < 1 || tamanhoPagina > 100)
        {
            throw new PedidoInvalidoException("Rever parâmetros de paginação.");
        }

        return await _repository.ConsultarAbertasGestorAsync(numeroPagina, tamanhoPagina);
    }

    public async Task<LicitacaoPublica> ObterAbertaAsync(long id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        return await _repository.ObterAbertaAsync(id)
               ?? throw new KeyNotFoundException("A licitação aberta indicada não existe.");
    }

    public async Task<LicitacaoDTO> CriarAsync(CriarLicitacaoDTO pedido)
    {
        long criadaPorId = _autorizacao.ExigirGestaoLicitacoes();

        ArgumentNullException.ThrowIfNull(pedido);

        await using var transacao = await _repository.IniciarAsync();

        var artigo = await transacao.ObterArtigoAsync(pedido.ArtigoId);

        if (artigo is null)
        {
            throw new KeyNotFoundException(
                "O artigo indicado não existe.");
        }

        if (!artigo.Ativo)
        {
            throw new PedidoInvalidoException(
                "Não é possível criar uma licitação para um artigo inativo.");
        }

        DateTimeOffset dataCriacao = _relogio.GetUtcNow();

        Licitacao licitacao;

        try
        {
            licitacao = Licitacao.Criar(
                pedido.ArtigoId,
                artigo.Unidade,
                pedido.QuantidadePretendida,
                criadaPorId,
                dataCriacao,
                pedido.PrazoSubmissao);
        }
        catch (ArgumentException erro)
        {
            throw new PedidoInvalidoException(erro.Message);
        }

        await transacao.GuardarAsync(licitacao);
        await transacao.ConfirmarAsync();

        return licitacao.ParaDTO(artigo);
    }

    public async Task<LicitacaoDTO> ObterAsync(long licitacaoId)
    {
        _autorizacao.ExigirGestaoLicitacoes();

        var licitacao = await _repository.ObterPorIdAsync(licitacaoId);
        if (licitacao is null)
        {
            throw new NotFoundException("A licitação indicada não existe.");
        }

        await using var transacao = await _repository.IniciarAsync();
        var artigo = await ObterArtigoDaLicitacaoAsync(transacao, licitacao);

        return licitacao.ParaDTO(artigo);
    }

    public async Task<LicitacaoDTO> EncerrarAsync(
        long licitacaoId,
        EncerrarLicitacaoDTO pedido)
    {
        long gestorId = _autorizacao.ExigirGestaoLicitacoes();

        ArgumentNullException.ThrowIfNull(pedido);

        if (string.IsNullOrWhiteSpace(pedido.Justificacao))
        {
            throw new PedidoInvalidoException(
                "A justificação de encerramento é obrigatória.");
        }

        long? propostaId = pedido.PropostaSelecionadaId;
        if (propostaId <= 0)
        {
            throw new PedidoInvalidoException(
                "O identificador da proposta selecionada é inválido.");
        }

        await using var transacao = await _repository.IniciarAsync();

        var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(licitacaoId);
        if (licitacao is null)
        {
            throw new NotFoundException("A licitação indicada não existe.");
        }

        if (licitacao.Estado != EstadoLicitacao.Aberto)
        {
            throw new ConflitoException("A licitação já se encontra encerrada.", "LICITACAO_ENCERRADA");
        }

        Proposta? proposta = null;
        if (propostaId.HasValue)
        {
            proposta = await transacao.ObterPropostaAsync(propostaId.Value);
            if (proposta is null)
            {
                throw new NotFoundException("A proposta indicada não existe.");
            }

            if (proposta.LicitacaoId != licitacao.Id)
            {
                throw new PedidoInvalidoException("A proposta indicada não pertence a esta licitação.");
            }
        }

        try
        {
            licitacao.Encerrar(proposta, pedido.Justificacao, gestorId, _relogio.GetUtcNow());
        }
        catch (LicitacaoEncerradaException ex)
        {
            throw new ConflitoException(ex.Message, "LICITACAO_ENCERRADA", ex);
        }
        catch (DomainException ex)
        {
            throw new PedidoInvalidoException(ex.Message);
        }

        var artigo = await ObterArtigoDaLicitacaoAsync(transacao, licitacao);

        await transacao.GuardarAsync(licitacao);
        await transacao.ConfirmarAsync();

        return licitacao.ParaDTO(artigo);
    }

    private static async Task<Artigo> ObterArtigoDaLicitacaoAsync(ITransacaoLicitacao transacao, Licitacao licitacao)
    {
        return await transacao.ObterArtigoAsync(licitacao.ArtigoId)
               ?? throw new NotFoundException("O artigo da licitação não existe.");
    }
}
