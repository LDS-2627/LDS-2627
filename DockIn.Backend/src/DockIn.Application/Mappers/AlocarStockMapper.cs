using DockIn.Application.DTOs;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class AlocarStockMapper
{
    public static ExistenciaAlocadaDto ToDto(this StockLocalizacao entidade)
    {
        return new ExistenciaAlocadaDto(entidade.LocalizacaoId,
            entidade.Quantidade,
            entidade.Versao);
    }
}