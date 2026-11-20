using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public class AlocacaoStock : IAlocacaoStock
{
    private readonly IAutorizacao _autorizacaoService;
    private readonly IInventarioRepository _inventarioRepository;

    public AlocacaoStock(IAutorizacao autorizacaoService, IInventarioRepository inventarioRepository)
    {
        _autorizacaoService = autorizacaoService;
        _inventarioRepository = inventarioRepository;
    }

    public async Task<AlocacaoStockDTO> AlocarAsync(AlocarStockDTO pedido)
    {
        if (pedido == null)
        {
            throw new ArgumentNullException(nameof(pedido));
        }

        _autorizacaoService.ExigirAlocacaoStock();
        ValidarPedido(pedido);

        Lote lote = await ObterLoteAsync(pedido.LoteId);
        Artigo artigo = await ObterArtigoAsync(lote.ArtigoId);

        Localizacao localOrigem = await ObterLocalizacaoAsync(pedido.LocalizacaoOrigemId);
        Localizacao localDestino = await ObterLocalizacaoAsync(pedido.LocalizacaoDestinoId);

        await ValidarDestinoAsync(lote, localDestino);

        // A origem tem de existir: alocar move stock já registado, nunca o cria.
        StockLocalizacao? origem = await _inventarioRepository.ObterStockAsync(localOrigem, lote);
        if (origem == null)
        {
            throw new PedidoInvalidoException("O lote não existe na localização de origem.");
        }

        // O destino pode ainda não ter este lote: cria a existência com quantidade zero.
        StockLocalizacao destino = await _inventarioRepository.GarantirStockComQuantidadeZeroAsync(localDestino, lote);

        try
        {
            origem.AlocarPara(destino, pedido.Quantidade, lote, artigo);
        }
        catch (ArgumentException ex)
        {
            throw new PedidoInvalidoException(ex.Message);
        }

        await _inventarioRepository.GuardarAsync();

        return new AlocacaoStockDTO(lote.Id,
            origem.ParaDTO(),
            destino.ParaDTO());
    }

    private static void ValidarPedido(AlocarStockDTO pedido)
    {
        if (pedido.Quantidade <= 0)
        {
            throw new PedidoInvalidoException("A quantidade a alocar deve ser positiva.");
        }

        if (pedido.LocalizacaoOrigemId == pedido.LocalizacaoDestinoId)
        {
            throw new PedidoInvalidoException("A localização de destino deve ser diferente da de origem.");
        }
    }

    private async Task<Lote> ObterLoteAsync(long loteId)
    {
        Lote? lote = await _inventarioRepository.ObterLoteAsync(loteId);
        if (lote == null)
        {
            throw new KeyNotFoundException("Lote não encontrado.");
        }

        return lote;
    }

    private async Task<Artigo> ObterArtigoAsync(long artigoId)
    {
        Artigo? artigo = await _inventarioRepository.ObterArtigoAsync(artigoId);
        if (artigo == null)
        {
            throw new KeyNotFoundException("Artigo não encontrado.");
        }

        return artigo;
    }

    private async Task<Localizacao> ObterLocalizacaoAsync(long localizacaoId)
    {
        Localizacao? localizacao = await _inventarioRepository.ObterLocalizacaoAsync(localizacaoId);
        if (localizacao == null)
        {
            throw new KeyNotFoundException(nameof(localizacaoId));
        }

        return localizacao;
    }

    private async Task ValidarDestinoAsync(Lote lote, Localizacao destino)
    {
        Armazem? armazem = await _inventarioRepository.ObterArmazemAsync(lote.ArmazemId);
        if (armazem == null)
        {
            throw new KeyNotFoundException("Armazém não encontrado.");
        }

        if (!armazem.Ativo)
        {
            throw new PedidoInvalidoException("O armazém do lote está inativo.");
        }

        if (!destino.Ativo)
        {
            throw new PedidoInvalidoException("A localização de destino está inativa.");
        }

        if (destino.ArmazemId != lote.ArmazemId)
        {
            throw new PedidoInvalidoException("A localização de destino não pertence ao armazém do lote.");
        }
    }
}