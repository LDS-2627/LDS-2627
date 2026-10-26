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
    public Task<MovimentoStockDto> RegistarAsync(RegistarAjusteDto pedido, CancellationToken ct = default)
    {
        var responsavel = operador.ExigirOperadorMobile();
        ArgumentNullException.ThrowIfNull(pedido);
        if (pedido.LocalizacaoId <= 0 || pedido.LoteId <= 0 || pedido.VersaoObservada < 0)
            throw new ArgumentException("Localização, lote ou versão observada inválidos.");

        return repository.ExecutarEmTransacaoAsync(async () =>
        {
            var stock = await repository.ObterStockComBloqueioAsync(pedido.LocalizacaoId, pedido.LoteId, ct)
                ?? throw new KeyNotFoundException("O lote não possui uma existência nesta localização.");

            // Uma contagem desatualizada é conflito, mesmo que a quantidade tenha voltado ao valor contado.
            if (stock.Versao != pedido.VersaoObservada)
                throw new ConflitoException("O stock foi alterado. Volte a consultar e repita a contagem.");
            if (stock.Versao == long.MaxValue)
                throw new ConflitoException("Limite de versão do stock atingido.");

            var lote = await repository.ObterLoteAsync(pedido.LoteId)
                ?? throw new KeyNotFoundException("Lote não encontrado.");
            var artigo = await repository.ObterArtigoAsync(lote.ArtigoId)
                ?? throw new KeyNotFoundException("Artigo não encontrado.");
            var localizacao = await repository.ObterLocalizacaoAsync(pedido.LocalizacaoId)
                ?? throw new KeyNotFoundException("Localização não encontrada.");
            if (localizacao.ArmazemId != lote.ArmazemId)
                throw new ConflitoException("A localização não pertence ao armazém do lote.");

            OperacaoStock movimento;
            try
            {
                // Ajustes aceitam inativos e expirados; corrigem stock já registado.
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
        }, ct);
    }

    public async Task<MovimentoStockDto> ObterAsync(long id, CancellationToken ct = default)
    {
        var responsavel = operador.ExigirOperadorMobile();
        if (id <= 0)
            throw new ArgumentException("Identificador de movimento inválido.");
        var movimento = await repository.ObterAjusteAsync(id, responsavel, ct)
            ?? throw new KeyNotFoundException("Ajuste não encontrado.");
        return movimento.ToDto();
    }
}
