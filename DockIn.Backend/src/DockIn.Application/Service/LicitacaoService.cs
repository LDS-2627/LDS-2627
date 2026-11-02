using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class LicitacaoService : ILicitacaoService
{
    public Task<PaginaDto<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina = 1, int tamanhoPagina = 30)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numeroPagina, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(tamanhoPagina, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tamanhoPagina, 100);

        return _repository.ConsultarAbertasAsync(numeroPagina, tamanhoPagina);
    }

    public async Task<LicitacaoPublica> ObterAbertaAsync(long id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        return await _repository.ObterAbertaAsync(id)
            ?? throw new KeyNotFoundException("A licitação aberta indicada não existe.");
    }

    private readonly ILicitacaoRepository _repository;
    private readonly TimeProvider _relogio;

    public LicitacaoService(
        ILicitacaoRepository repository,
        TimeProvider? relogio = null)
    {
        _repository = repository
            ?? throw new ArgumentNullException(nameof(repository));

        _relogio = relogio ?? TimeProvider.System;
    }

    public async Task<LicitacaoDto> CriarAsync(
        CriarLicitacaoDto pedido,
        long criadaPorId)
    {
        if (criadaPorId <= 0)
        {
            throw new UnauthorizedAccessException(
                "Não foi possível identificar o autor da licitação.");
        }

        var dados = LicitacaoMapper.ParaDadosCriacao(pedido);

        await using var transacao = await _repository.IniciarAsync();

        var artigo = await transacao.ObterArtigoAsync(dados.ArtigoId);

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
            licitacao = LicitacaoMapper.ParaModelo(
                dados.ArtigoId,
                artigo.Unidade,
                dados.QuantidadePretendida,
                criadaPorId,
                dataCriacao,
                dados.PrazoSubmissao);
        }
        catch (ArgumentException erro)
        {
            throw new PedidoInvalidoException(erro.Message);
        }

        await transacao.GuardarAsync(licitacao);
        await transacao.ConfirmarAsync();

        return licitacao.ParaDto();
    }
}
