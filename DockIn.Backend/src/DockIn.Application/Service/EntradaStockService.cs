using System.Globalization;
using System.Text.RegularExpressions;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Mappers;
using DockIn.Domain.Entidades;

namespace DockIn.Application.Servicos;

public sealed class EntradaStockService(
    IEntradaStockRepository repository,
    IOperadorEntradaAtual operador,
    TimeProvider relogio,
    IInventarioRepository inventarioRepository) : IEntradaStockService
{
    public async Task<MovimentoStockDto> RegistarAsync(RegistarEntradaStockDto pedido, CancellationToken ct = default)
    {
        var responsavel = operador.ExigirOperadorMobile();
        if (responsavel <= 0)
        {
            throw new UnauthorizedAccessException("Responsável inválido.");
        }

        ArgumentNullException.ThrowIfNull(pedido);
        var localizacaoId = LerId(pedido.LocalizacaoId);
        var quantidade = LerQuantidade(pedido.Quantidade);
        if ((pedido.LoteId is null) == (pedido.NovoLote is null))
        {
            throw new ArgumentException("Indique loteId ou novoLote, exclusivamente.");
        }

        long? loteId = pedido.LoteId is null ? null : LerId(pedido.LoteId);
        long? artigoNovoId = pedido.NovoLote is null ? null : LerId(pedido.NovoLote.ArtigoId);
        if (pedido.NovoLote is not null && string.IsNullOrWhiteSpace(pedido.NovoLote.Referencia))
        {
            throw new PedidoInvalidoException("Referência obrigatória para um lote novo.");
        }

        await using var transacao = await repository.IniciarAsync(ct);
        var destino = await transacao.ObterDestinoAsync(localizacaoId, ct)
            ?? throw new KeyNotFoundException("Localização não encontrada.");
        if (!destino.LocalizacaoAtiva || !destino.ArmazemAtivo)
        {
            throw new RecursoInativoException("A localização e o armazém devem estar ativos.");
        }

        var lote = loteId.HasValue ? await transacao.ObterLoteAsync(loteId.Value, ct)
            ?? throw new KeyNotFoundException("Lote não encontrado.") : null;
        if (lote is not null && lote.ArmazemId != destino.ArmazemId)
        {
            throw new PedidoInvalidoException("A localização deve pertencer ao armazém do lote.");
        }

        var artigoId = lote?.ArtigoId ?? artigoNovoId!.Value;
        var artigo = await transacao.ObterArtigoAsync(artigoId, ct)
            ?? throw new KeyNotFoundException("Artigo não encontrado.");
        if (!artigo.Ativo)
        {
            throw new RecursoInativoException("Artigo inativo.");
        }

        if (!artigo.ExigeValidade.HasValue)
        {
            throw new ConfiguracaoPendenteException("Defina a regra de validade do artigo antes de registar entradas.");
        }

        var agora = relogio.GetUtcNow();
        try
        {
            EntradaStock.ValidarQuantidade(artigo.Unidade, quantidade);
            EntradaStock.ValidarValidade(lote?.Validade ?? pedido.NovoLote?.Validade,
                artigo.ExigeValidade.Value, DateOnly.FromDateTime(agora.UtcDateTime));
        }
        catch (ArgumentException ex)
        {
            throw new PedidoInvalidoException(ex.Message);
        }

        if (lote is null)
        {
            var novo = pedido.NovoLote!;
            var referencia = novo.Referencia.Trim();
            if (await transacao.ExisteReferenciaAsync(artigoId, referencia, ct))
            {
                throw new ConflitoException("Referência já existente neste artigo; utilize loteId.");
            }

            lote = await transacao.CriarLoteAsync(artigoId, destino.ArmazemId, referencia, novo.Validade, ct);
        }

        var stock = await transacao.ObterOuCriarStockAsync(localizacaoId, lote.Id, ct);
        decimal novaQuantidade;
        try
        {
            novaQuantidade = EntradaStock.Somar(artigo.Unidade, stock.Quantidade, quantidade);
        }
        catch (ArgumentException ex)
        {
            throw new PedidoInvalidoException(ex.Message);
        }

        var movimento = await transacao.GuardarEntradaAsync(stock, novaQuantidade, responsavel, agora, ct);
        var resposta = MovimentoStockMapper.ToDto(movimento);
        await transacao.ConfirmarAsync(ct);
        return resposta;
    }

    public async Task<MovimentoStockDto> ObterAsync(string id, CancellationToken ct = default)
    {
        var responsavel = operador.ExigirOperadorMobile();
        var movimento = await inventarioRepository.ObterMovimentoAsync(LerId(id), responsavel)
            ?? throw new KeyNotFoundException("Movimento não encontrado.");
        return MovimentoStockMapper.ToDto(movimento);
    }

    private static long LerId(string? valor)
    {
        if (valor is null || !Regex.IsMatch(valor, "^[0-9]+$") ||
            !long.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
        {
            throw new ArgumentException("Identificador inválido: utilize uma string com um inteiro positivo.");
        }

        return id;
    }

    private static decimal LerQuantidade(string? valor)
    {
        if (valor is null || !Regex.IsMatch(valor, "^[0-9]+(?:\\.[0-9]+)?$") ||
            !decimal.TryParse(valor, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var quantidade))
        {
            throw new ArgumentException("Quantidade inválida: utilize uma string decimal sem separadores de milhares.");
        }

        var ponto = valor.IndexOf('.');
        if (ponto >= 0 && valor.Length - ponto - 1 > 3)
        {
            throw new PedidoInvalidoException("Quantidade com mais de três casas decimais.");
        }

        return quantidade;
    }
}
