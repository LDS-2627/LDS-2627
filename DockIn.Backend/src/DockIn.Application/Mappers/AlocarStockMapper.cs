using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Existencias;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class AlocarStockMapper
{
    public static ExistenciaAlocadaDTO ParaDTO(this StockLocalizacao entidade)
    {
        return new ExistenciaAlocadaDTO(entidade.LocalizacaoId,
            entidade.Quantidade,
            entidade.Versao);
    }
}