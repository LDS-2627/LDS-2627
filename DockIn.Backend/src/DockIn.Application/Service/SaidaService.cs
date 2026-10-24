using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public class SaidaService : ISaidaStock
{
    private readonly IInventarioRepository _repository;
    private readonly IOperadorEntradaAtual _entradaAtual;
    private readonly TimeProvider _relogio;

    public SaidaService(IInventarioRepository repository, IOperadorEntradaAtual entradaAtual, TimeProvider relogio)
    {
        _repository = repository;
        _entradaAtual = entradaAtual;
        _relogio = relogio;
    }

    public async Task<MovimentoStockDto> RegistarSaidaAsync(RegistarSaidaDto dto)
    {
        long id = _entradaAtual.ExigirOperadorMobile();

        if (dto == null)
        {
            throw new ArgumentNullException(nameof(dto));
        }

        Lote? lote = await _repository.ObterLoteAsync(dto.LoteId);
        if (lote == null)
        {
            throw new KeyNotFoundException("Lote não encontrado.");
        }

        Artigo? artigo = await _repository.ObterArtigoAsync(lote.ArtigoId);
        if (artigo == null)
        {
            throw new KeyNotFoundException("Artigo não encontrado.");
        }

        Localizacao? localizacao = await _repository.ObterLocalizacaoAsync(dto.LocalizacaoId);
        if (localizacao == null)
        {
            throw new KeyNotFoundException("Localização não encontrada.");
        }

        StockLocalizacao? stock = await _repository.ObterStockAsync(localizacao, lote);
        if (stock == null)
        {
            throw new PedidoInvalidoException("O lote não existe nesta localização.");
        }

        // Stock insuficiente é conflito com o estado atual (409), não pedido inválido (422).
        if (dto.Quantidade > stock.Quantidade)
        {
            throw new ConflitoException("A quantidade é superior à disponível nesta localização.");
        }

        OperacaoStock movimento;
        try
        {
            movimento = stock.RegistarSaida(dto.Quantidade,
                lote,
                artigo,
                id,
                _relogio.GetUtcNow());
        }
        catch (ArgumentException exception)
        {
            throw new PedidoInvalidoException(exception.Message);
        }

        _repository.AdicionarMovimento(movimento);
        await _repository.GuardarAsync();

        return movimento.ToDto();
    }
}