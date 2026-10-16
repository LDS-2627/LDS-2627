using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Domain.Entidades;
namespace DockIn.Application.Mappers;

public static class MovimentoStockMapper
{
    public static MovimentoStockDTO ToDTO(MovimentoEntrada movimento) => new(
        movimento.Id.ToString(CultureInfo.InvariantCulture),
        movimento.StockLocalizacaoId.ToString(CultureInfo.InvariantCulture),
        movimento.UtilizadorId.ToString(CultureInfo.InvariantCulture), movimento.Tipo,
        movimento.QuantidadeAnterior.ToString("0.###", CultureInfo.InvariantCulture),
        movimento.QuantidadeNova.ToString("0.###", CultureInfo.InvariantCulture), null,
        movimento.Data.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture));
}
