using System.Globalization;
using System.Text.RegularExpressions;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Mappers;
using DockIn.Domain.Entidades;
using DockIn.Domain.Models;

namespace DockIn.Application.Servicos;

public sealed class EntradaStockService : IEntradaStockService
{
    private IInventarioRepository _inventarioRepository;
    private IAutorizacao _autorizacao;
    private TimeProvider _relogio;

    public EntradaStockService(IInventarioRepository inventarioRepository, IAutorizacao autorizacao,
        TimeProvider relogio)
    {
        _inventarioRepository = inventarioRepository;
        _autorizacao = autorizacao;
        _relogio = relogio;
    }

    public async Task<MovimentoStockDto> RegistarAsync(RegistarEntradaStockDto pedido)
    {
        long operadorId = _autorizacao.ExigirOperadorMobile();

        Artigo? artigo = await _inventarioRepository.ObterArtigoAsync(pedido.NovoLote.ArtigoId);
        if (artigo == null)
        {
            throw new ArgumentNullException(nameof(pedido.NovoLote.ArtigoId));
        }



        PoliticaQuantidade.ValidarQuantidade(artigo.Unidade, pedido.Quantidade);

        if (operadorId <= 0)
        {
            throw new UnauthorizedAccessException("Responsável inválido.");
        }

        if (pedido == null)
        {
            throw new ArgumentNullException(nameof(pedido));
        }

        Localizacao? localizacao = await _inventarioRepository.ObterLocalizacaoAsync(pedido.LocalizacaoId);
        if (localizacao == null)
        {
            throw new ArgumentNullException(nameof(pedido.LocalizacaoId));
        }

        Lote? lote = await _inventarioRepository.ObterLoteAsync(pedido.LoteId);
        if (lote == null)
        {
            throw new ArgumentNullException(nameof(pedido.LoteId));
        }

        StockLocalizacao stock = await _inventarioRepository.GarantirStockComQuantidadeZeroAsync(localizacao, lote);
    }

    public Task<MovimentoStockDto> RegistarAsync(RegistarEntradaStockDto pedido, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }


}