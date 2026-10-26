using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class AjusteInventarioService(
    IInventarioRepository repository,
    IOperadorEntradaAtual operador,
    TimeProvider relogio) : IAjusteInventarioService
{
    public async Task<MovimentoStockDto> RegistarAsync(RegistarAjusteDto pedido)
    {
        var responsavel = operador.ExigirOperadorMobile();
        ArgumentNullException.ThrowIfNull(pedido);
        if (pedido.LocalizacaoId <= 0 || pedido.LoteId <= 0 || pedido.VersaoObservada < 0)
            throw new ArgumentException("Localização, lote ou versão observada inválidos.");

        var lote = await repository.ObterLoteAsync(pedido.LoteId)
            ?? throw new KeyNotFoundException("Lote não encontrado.");
        var artigo = await repository.ObterArtigoAsync(lote.ArtigoId)
            ?? throw new KeyNotFoundException("Artigo não encontrado.");
        var localizacao = await repository.ObterLocalizacaoAsync(pedido.LocalizacaoId)
            ?? throw new KeyNotFoundException("Localização não encontrada.");
        if (localizacao.ArmazemId != lote.ArmazemId)
            throw new ConflitoException("A localização não pertence ao armazém do lote.");

        var stock = await repository.ObterStockAsync(localizacao, lote)
            ?? throw new KeyNotFoundException("O lote não possui uma existência nesta localização.");

        // A versão é comparada antes da quantidade; o EF confirma-a novamente ao guardar.
        if (stock.Versao != pedido.VersaoObservada)
            throw new ConflitoException("O stock foi alterado. Volte a consultar e repita a contagem.");
        if (stock.Versao == long.MaxValue)
            throw new ConflitoException("Limite de versão do stock atingido.");
        if (stock.Quantidade == pedido.Quantidade)
            throw new PedidoInvalidoException("A quantidade contada deve ser diferente da quantidade atual.");

        OperacaoStock movimento;
        try
        {
            movimento = stock.Ajustar(pedido.Quantidade, pedido.Justificacao!, lote, artigo,
                responsavel, relogio.GetUtcNow());
        }
        catch (ArgumentException ex)
        {
            throw new PedidoInvalidoException(ex.Message);
        }

        repository.AdicionarMovimento(movimento);
        await repository.GuardarAsync();
        return movimento.ToDto();
    }

    public async Task<MovimentoStockDto> ObterAsync(long id)
    {
        var responsavel = operador.ExigirOperadorMobile();
        if (id <= 0)
            throw new ArgumentException("Identificador de movimento inválido.");
        var movimento = await repository.ObterAjusteAsync(id, responsavel)
            ?? throw new KeyNotFoundException("Ajuste não encontrado.");
        return movimento.ToDto();
    }
}
