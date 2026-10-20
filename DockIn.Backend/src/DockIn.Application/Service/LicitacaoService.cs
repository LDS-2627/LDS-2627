using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class LicitacaoService : ILicitacaoService
{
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