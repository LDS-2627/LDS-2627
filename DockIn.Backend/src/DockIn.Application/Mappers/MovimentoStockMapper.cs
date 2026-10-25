using DockIn.Application.DTOs;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class MovimentoStockMapper
{
    // F012 (I031): o movimento ainda traz a quantidade anterior e a nova; a resultante é a nova.
    public static MovimentoStockDto ToDto(this MovimentoEntrada movimento)
    {
        return new
        (
            movimento.Id,
            movimento.StockLocalizacaoId,
            movimento.UtilizadorId,
            Enum.Parse<TipoOperacaoStock>(movimento.Tipo),
            movimento.QuantidadeResultante,
            null,
            movimento.Data);
    }

    public static MovimentoStockDto ToDto(this OperacaoStock movimento)
    {
        return new(
            movimento.Id,
            movimento.StockLocalizacaoId,
            movimento.UtilizadorId,
            movimento.Tipo,
            movimento.QuantidadeResultante,
            movimento.Justificacao,
            movimento.Data);
    }
}