using DockIn.Application.DTOs;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class MovimentoStockMapper
{
    public static MovimentoStockDTO ParaDTO(this OperacaoStock movimento)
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